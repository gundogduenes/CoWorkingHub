using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Bookings;
using CoWorkingHub.Services.Notifications;
using CoWorkingHub.Services.Payments;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Subscriptions;

public class SubscriptionRenewalService(
    AppDbContext db,
    IDeskAllocationService deskService,
    IBookingService bookingService,
    IPaymentProvider paymentProvider,
    INotificationService notificationService) : ISubscriptionRenewalService
{
    public const int ReminderDays = 3;
    public const int GraceDays = 7;

    public async Task RunAsync()
    {
        await SendRemindersAsync();
        await EndSubscriptionsAsync();
        await RetryGracePeriodsAsync();
        await StartScheduledAsync();
    }

    private async Task SendRemindersAsync()
    {
        var today = TurkeyTime.Today;
        var subscriptions = await db.Subscriptions
            .Include(s => s.Venue)
            .Where(s => s.Status == SubscriptionStatus.Active && s.RenewalReminderSentAt == null
                && s.EndDate >= today && s.EndDate <= today.AddDays(ReminderDays))
            .ToListAsync();

        foreach (var subscription in subscriptions)
        {
            // A scheduled package change takes over, so no reminder
            if (!await HasScheduledNextAsync(subscription.Id))
            {
                var text = subscription.AutoRenew
                    ? $"{subscription.PackageName} at {subscription.Venue.Name} renews on {subscription.EndDate.AddDays(1):dd.MM.yyyy}."
                    : $"{subscription.PackageName} at {subscription.Venue.Name} ends on {subscription.EndDate:dd.MM.yyyy}.";
                await NotifyAdminsAsync(subscription.CompanyId, "Subscription ends soon", text);
            }

            subscription.RenewalReminderSentAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
    }

    // Ended subscriptions expire; auto renew ones get a new period that starts the next day
    private async Task EndSubscriptionsAsync()
    {
        var today = TurkeyTime.Today;
        var subscriptions = await db.Subscriptions
            .Include(s => s.Venue)
            .Include(s => s.Package).ThenInclude(p => p.Prices)
            .Where(s => s.Status == SubscriptionStatus.Active && s.EndDate < today)
            .ToListAsync();

        foreach (var subscription in subscriptions)
        {
            // Keeps the desk lock until the renewal is saved
            await using var transaction = await db.Database.BeginTransactionAsync();
            subscription.Status = SubscriptionStatus.Expired;

            if (subscription.AutoRenew && !subscription.Renewed && !await HasScheduledNextAsync(subscription.Id))
            {
                var error = await RenewAsync(subscription);
                if (error is not null)
                {
                    await NotifyAdminsAsync(subscription.CompanyId, "Subscription not renewed",
                        $"{subscription.PackageName} at {subscription.Venue.Name}: {error}");
                }
            }
            else if (!await HasScheduledNextAsync(subscription.Id))
            {
                await NotifyAdminsAsync(subscription.CompanyId, "Subscription ended",
                    $"{subscription.PackageName} at {subscription.Venue.Name} ended on {subscription.EndDate:dd.MM.yyyy}.");
            }

            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }

    // Creates the next period as Scheduled; it is paid in StartScheduledAsync. Returns an error text or null.
    private async Task<string?> RenewAsync(Subscription old)
    {
        var package = old.Package;
        if (!package.IsActive || old.Venue.Status != VenueStatus.Active || old.Venue.PublishedAt is null)
        {
            return "the package is no longer offered.";
        }

        // Renews for the same months at today's price
        var option = package.Prices.FirstOrDefault(p => p.Months == old.DurationMonths);
        if (option is null)
        {
            return $"the package is no longer offered for {old.DurationMonths} months.";
        }

        var startDate = old.EndDate.AddDays(1);
        var endDate = SubscriptionMonth.GetEndDate(startDate, option.Months);

        if (package.DeskCount > 0 || package.PrivateOfficeCount > 0)
        {
            await deskService.LockSpacesAsync(package.VenueId);
        }

        var desks = new List<Space>();
        if (package.DeskCount > 0)
        {
            desks = await deskService.PickKeepingDesksAsync(package.VenueId, old.Id, startDate, endDate, package.DeskCount);
            if (desks.Count == 0)
            {
                var zone = (await deskService.GetZoneOptionsAsync(package.VenueId, startDate, endDate, package.DeskCount)).FirstOrDefault();
                if (zone is not null)
                {
                    desks = await deskService.PickDesksAsync(package.VenueId, zone.Id, startDate, endDate, package.DeskCount);
                }
            }

            if (desks.Count == 0)
            {
                return "there are not enough free desks.";
            }
        }

        // The same offices again when they are still free
        var offices = new List<Space>();
        if (package.PrivateOfficeCount > 0)
        {
            offices = await deskService.PickOfficesAsync(package.VenueId, old.Id, startDate, endDate, package.PrivateOfficeCount);
            if (offices.Count == 0)
            {
                return "there are not enough free private offices.";
            }
        }

        var commissionRate = await db.PlatformSettings.Select(s => s.SubscriptionCommissionRate).FirstAsync();
        var subscription = SubscriptionService.FromPackage(old.CompanyId, package, option, commissionRate,
            startDate, endDate, true, SubscriptionStatus.Scheduled);
        subscription.PreviousSubscriptionId = old.Id;
        db.Subscriptions.Add(subscription);

        foreach (var desk in desks.Concat(offices))
        {
            db.DeskAllocations.Add(new DeskAllocation
            {
                SubscriptionId = subscription.Id,
                SpaceId = desk.Id,
                StartDate = startDate,
                EndDate = endDate
            });
        }

        old.Renewed = true;
        return null;
    }

    // Retried once a day; after the grace days the subscription expires
    private async Task RetryGracePeriodsAsync()
    {
        var today = TurkeyTime.Today;
        var todayStart = TurkeyTime.ToUtc(today, 0);
        var subscriptions = await db.Subscriptions
            .Include(s => s.Venue)
            .Include(s => s.Company)
            .Where(s => s.Status == SubscriptionStatus.GracePeriod)
            .Where(s => !db.Payments.Any(p => p.SubscriptionId == s.Id && p.Status == PaymentStatus.Failed && p.CreatedAt >= todayStart))
            .ToListAsync();

        foreach (var subscription in subscriptions)
        {
            // A closed company is never charged
            if (subscription.GraceUntil is null || subscription.GraceUntil < today || subscription.Company.ClosedAt is not null)
            {
                subscription.Status = SubscriptionStatus.Expired;
                await db.SaveChangesAsync();
                await bookingService.CancelUpcomingForSubscriptionAsync(subscription.Id);
                await NotifyAdminsAsync(subscription.CompanyId, "Subscription expired",
                    $"{subscription.PackageName} at {subscription.Venue.Name} expired because the payment failed.");
                await db.SaveChangesAsync();
                continue;
            }

            await ChargeAsync(subscription);
        }
    }

    private async Task StartScheduledAsync()
    {
        var today = TurkeyTime.Today;
        var subscriptions = await db.Subscriptions
            .Include(s => s.Venue)
            .Where(s => s.Status == SubscriptionStatus.Scheduled && s.StartDate <= today && s.Company.ClosedAt == null)
            .ToListAsync();

        foreach (var subscription in subscriptions)
        {
            await ChargeAsync(subscription);
        }
    }

    // Charges the default company card; on failure the subscription is in its grace period
    private async Task ChargeAsync(Subscription subscription)
    {
        var cards = await db.PaymentMethods
            .Where(p => p.CompanyId == subscription.CompanyId && !p.IsDeleted)
            .OrderByDescending(p => p.IsDefault)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();
        var card = cards.FirstOrDefault(p => !CardExpiry.IsExpired(p.ExpMonth, p.ExpYear));

        var payment = new Payment
        {
            Type = PaymentType.Subscription,
            Amount = subscription.Price,
            PaymentMethodId = card?.Id,
            CompanyId = subscription.CompanyId,
            VenueId = subscription.VenueId,
            SubscriptionId = subscription.Id
        };

        var charge = card is null
            ? new ProviderResult(false, null, "The company has no valid card.")
            : await paymentProvider.ChargeAsync(card.ProviderToken, subscription.Price);
        var dates = $"{subscription.StartDate:dd.MM.yyyy} - {subscription.EndDate:dd.MM.yyyy}";

        if (charge.Succeeded)
        {
            payment.Status = PaymentStatus.Succeeded;
            payment.CommissionAmount = PaymentMath.Commission(subscription.Price, subscription.CommissionRate);
            payment.ProviderReference = charge.Reference;
            subscription.Status = SubscriptionStatus.Active;
            subscription.GraceUntil = null;
            await NotifyAdminsAsync(subscription.CompanyId, "Subscription started",
                $"{subscription.PackageName} at {subscription.Venue.Name}, {dates}. ₺{subscription.Price:N2} was charged.");
        }
        else
        {
            payment.Status = PaymentStatus.Failed;
            payment.FailureReason = charge.Error;
            if (subscription.Status != SubscriptionStatus.GracePeriod)
            {
                subscription.Status = SubscriptionStatus.GracePeriod;
                subscription.GraceUntil = subscription.StartDate.AddDays(GraceDays - 1);
            }

            await NotifyAdminsAsync(subscription.CompanyId, "Subscription payment failed",
                $"{subscription.PackageName} at {subscription.Venue.Name}: {charge.Error} We will try again daily until {subscription.GraceUntil:dd.MM.yyyy}.");
        }

        db.Payments.Add(payment);
        await db.SaveChangesAsync();
    }

    private Task<bool> HasScheduledNextAsync(Guid subscriptionId)
    {
        return db.Subscriptions.AnyAsync(s => s.PreviousSubscriptionId == subscriptionId
            && SubscriptionStatuses.Holding.Contains(s.Status));
    }

    private async Task NotifyAdminsAsync(Guid companyId, string title, string text)
    {
        var admins = await db.CompanyMemberships.AdminIds(companyId).ToListAsync();
        foreach (var adminId in admins)
        {
            notificationService.Add(adminId, title, text);
        }
    }
}
