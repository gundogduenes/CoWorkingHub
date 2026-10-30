using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Notifications;
using CoWorkingHub.Services.Payments;
using CoWorkingHub.ViewModels.Bookings;
using CoWorkingHub.ViewModels.CompanyPanel;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Subscriptions;

public class SubscriptionService(
    AppDbContext db,
    IPackageService packageService,
    IDeskAllocationService deskService,
    IPaymentProvider paymentProvider,
    INotificationService notificationService) : ISubscriptionService
{
    private const string NotFound = "Subscription not found.";

    public async Task<CompanySubscriptionsViewModel> GetCompanyListAsync(Guid companyId)
    {
        var today = TurkeyTime.Today;
        var subscriptions = await db.Subscriptions
            .AsNoTracking()
            .Include(s => s.Venue)
            .Include(s => s.Package)
            .Include(s => s.DeskAllocations).ThenInclude(a => a.Space).ThenInclude(d => d.Zone)
            .Where(s => s.CompanyId == companyId)
            .OrderByDescending(s => s.StartDate)
            .ToListAsync();

        var current = subscriptions.Where(s => IsCurrent(s, today)).OrderBy(s => s.StartDate).ToList();
        var items = new List<CompanySubscriptionItemViewModel>();
        foreach (var subscription in current)
        {
            var item = ToCompanyItem(subscription);
            item.Desks = subscription.DeskAllocations
                .Where(a => a.EndDate >= today)
                .OrderBy(a => a.StartDate)
                .ThenBy(a => a.Space.PositionIndex)
                .Select(a => a.Space.Zone is null ? a.Space.Name : $"{a.Space.Zone.Name} - {a.Space.Name}")
                .ToList();

            var (monthStart, monthEnd) = SubscriptionMonth.Get(subscription.StartDate, today);
            item.MeetingRoomHoursUsed = await GetUsedHoursAsync(subscription.Id, SpaceType.MeetingRoom, monthStart, monthEnd);
            item.PrivateOfficeHoursUsed = await GetUsedHoursAsync(subscription.Id, SpaceType.PrivateOffice, monthStart, monthEnd);
            items.Add(item);
        }

        return new CompanySubscriptionsViewModel
        {
            Current = items,
            Past = subscriptions.Where(s => !IsCurrent(s, today)).Select(ToCompanyItem).ToList()
        };
    }

    public async Task<SubscribeViewModel?> GetSubscribeFormAsync(Guid companyId, Guid packageId)
    {
        var package = await FindPackageAsync(packageId);
        if (package is null)
        {
            return null;
        }

        var startDate = TurkeyTime.Today;
        var model = new SubscribeViewModel
        {
            PackageId = package.Id,
            VenueId = package.VenueId,
            VenueName = package.Venue.Name,
            StartDate = startDate,
            EndDate = GetEndDate(startDate, package.DurationMonths),
            Package = (await packageService.GetActiveAsync(package.VenueId)).First(p => p.Id == package.Id),
            Cards = await GetCompanyCardsAsync(companyId)
        };
        model.PaymentMethodId = model.Cards.FirstOrDefault(c => c.IsDefault)?.Id ?? model.Cards.FirstOrDefault()?.Id;

        if (package.DeskCount > 0)
        {
            model.Zones = await deskService.GetZoneOptionsAsync(package.VenueId, model.StartDate, model.EndDate, package.DeskCount);
            model.ZoneId = model.Zones.FirstOrDefault()?.Id;
        }

        model.BlockedReason = await GetBlockedReasonAsync(companyId, package, model.Zones);
        return model;
    }

    public async Task<ServiceResult> SubscribeAsync(Guid userId, Guid companyId, SubscribeViewModel model)
    {
        var package = await FindPackageAsync(model.PackageId);
        if (package is null)
        {
            return ServiceResult.Fail("This package can't be bought.");
        }

        var card = await db.PaymentMethods.FirstOrDefaultAsync(p =>
            p.Id == model.PaymentMethodId && p.CompanyId == companyId && !p.IsDeleted);
        if (card is null || CardExpiry.IsExpired(card.ExpMonth, card.ExpYear))
        {
            return ServiceResult.Fail("Please choose a valid company card.");
        }

        if (package.DeskCount > 0 && model.ZoneId is null)
        {
            return ServiceResult.Fail("Please choose a zone for your desks.");
        }

        var startDate = TurkeyTime.Today;
        var endDate = GetEndDate(startDate, package.DurationMonths);
        var commissionRate = await db.PlatformSettings.Select(s => s.SubscriptionCommissionRate).FirstAsync();
        var commission = Math.Round(package.Price * commissionRate / 100, 2);

        await using var transaction = await db.Database.BeginTransactionAsync();

        // One purchase at a time for the company, and for the venue's desks
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM \"Companies\" WHERE \"Id\" = {companyId} FOR UPDATE");
        if (package.DeskCount > 0)
        {
            await deskService.LockDesksAsync(package.VenueId);
        }

        if (await HasCurrentAsync(companyId, package.VenueId))
        {
            return ServiceResult.Fail("Your company already has a subscription at this venue.");
        }

        var desks = new List<Space>();
        if (package.DeskCount > 0)
        {
            desks = await deskService.PickDesksAsync(package.VenueId, model.ZoneId!.Value, startDate, endDate, package.DeskCount);
            if (desks.Count == 0)
            {
                return ServiceResult.Fail("This zone doesn't have enough free desks anymore. Please choose another zone.");
            }
        }

        var charge = await paymentProvider.ChargeAsync(card.ProviderToken, package.Price);
        if (!charge.Succeeded)
        {
            db.Payments.Add(new Payment
            {
                Type = PaymentType.Subscription,
                Status = PaymentStatus.Failed,
                Amount = package.Price,
                PaymentMethodId = card.Id,
                PayerUserId = userId,
                CompanyId = companyId,
                VenueId = package.VenueId,
                FailureReason = charge.Error
            });
            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Fail(charge.Error!);
        }

        var subscription = new Subscription
        {
            CompanyId = companyId,
            VenueId = package.VenueId,
            PackageId = package.Id,
            PackageName = package.Name,
            DurationMonths = package.DurationMonths,
            Price = package.Price,
            CommissionRate = commissionRate,
            MeetingRoomHoursPerMonth = package.MeetingRoomHoursPerMonth,
            PrivateOfficeHoursPerMonth = package.PrivateOfficeHoursPerMonth,
            DeskCount = package.DeskCount,
            StartDate = startDate,
            EndDate = endDate,
            AutoRenew = model.AutoRenew,
            Status = SubscriptionStatus.Active
        };
        db.Subscriptions.Add(subscription);

        foreach (var desk in desks)
        {
            db.DeskAllocations.Add(new DeskAllocation
            {
                SubscriptionId = subscription.Id,
                SpaceId = desk.Id,
                StartDate = startDate,
                EndDate = endDate
            });
        }

        db.Payments.Add(new Payment
        {
            Type = PaymentType.Subscription,
            Status = PaymentStatus.Succeeded,
            Amount = package.Price,
            CommissionAmount = commission,
            PaymentMethodId = card.Id,
            PayerUserId = userId,
            CompanyId = companyId,
            VenueId = package.VenueId,
            SubscriptionId = subscription.Id,
            ProviderReference = charge.Reference
        });

        await NotifyAsync(subscription, package);

        try
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        catch
        {
            // The money goes back if the subscription can't be saved
            await paymentProvider.RefundAsync(charge.Reference!, package.Price);
            throw;
        }

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetAutoRenewAsync(Guid companyId, Guid subscriptionId, bool enabled)
    {
        var today = TurkeyTime.Today;
        var subscription = await db.Subscriptions.FirstOrDefaultAsync(s => s.Id == subscriptionId && s.CompanyId == companyId);
        if (subscription is null || !IsCurrent(subscription, today))
        {
            return ServiceResult.Fail(NotFound);
        }

        subscription.AutoRenew = enabled;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<VenueSubscribersViewModel> GetVenueSubscribersAsync(Guid venueId, string? tab, bool isManager)
    {
        var today = TurkeyTime.Today;
        tab = tab == "past" ? "past" : "current";

        var subscriptions = await db.Subscriptions
            .AsNoTracking()
            .Include(s => s.Company)
            .Include(s => s.Package)
            .Include(s => s.DeskAllocations).ThenInclude(a => a.Space).ThenInclude(d => d.Zone)
            .Where(s => s.VenueId == venueId)
            .ToListAsync();

        var current = subscriptions.Where(s => IsCurrent(s, today)).OrderBy(s => s.StartDate).ToList();
        var past = subscriptions.Where(s => !IsCurrent(s, today)).OrderByDescending(s => s.EndDate).ToList();

        return new VenueSubscribersViewModel
        {
            Tab = tab,
            CurrentCount = current.Count,
            PastCount = past.Count,
            IsManager = isManager,
            Items = (tab == "past" ? past : current).Select(s => new VenueSubscriptionItemViewModel
            {
                Id = s.Id,
                CompanyName = s.Company.Name,
                PackageName = s.PackageName,
                Color = s.Package.Color,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                Status = s.Status,
                AutoRenew = s.AutoRenew,
                MeetingRoomHoursPerMonth = s.MeetingRoomHoursPerMonth,
                PrivateOfficeHoursPerMonth = s.PrivateOfficeHoursPerMonth,
                DeskCount = s.DeskCount,
                // Current desks only; past rows show the last ones
                Desks = s.DeskAllocations
                    .Where(a => tab == "past" || a.EndDate >= today)
                    .OrderBy(a => a.Space.PositionIndex)
                    .Select(a => new AllocatedDeskViewModel
                    {
                        AllocationId = a.Id,
                        SpaceId = a.SpaceId,
                        SpaceName = a.Space.Name,
                        ZoneName = a.Space.Zone?.Name
                    })
                    .ToList()
            }).ToList()
        };
    }

    private static bool IsCurrent(Subscription subscription, DateOnly today)
    {
        return subscription.EndDate >= today
            && (subscription.Status == SubscriptionStatus.Active
                || subscription.Status == SubscriptionStatus.GracePeriod
                || subscription.Status == SubscriptionStatus.Scheduled);
    }

    private Task<bool> HasCurrentAsync(Guid companyId, Guid venueId)
    {
        var today = TurkeyTime.Today;
        return db.Subscriptions.AnyAsync(s => s.CompanyId == companyId && s.VenueId == venueId && s.EndDate >= today
            && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.GracePeriod
                || s.Status == SubscriptionStatus.Scheduled));
    }

    // Last day of the subscription; a 1-month package from 15.01 ends on 14.02
    private static DateOnly GetEndDate(DateOnly startDate, int months)
    {
        return startDate.AddMonths(months).AddDays(-1);
    }

    // Active package of a live venue
    private Task<Package?> FindPackageAsync(Guid packageId)
    {
        return db.Packages
            .Include(p => p.Venue)
            .FirstOrDefaultAsync(p => p.Id == packageId && p.IsActive
                && p.Venue.Status == VenueStatus.Active && p.Venue.PublishedAt != null);
    }

    private async Task<string?> GetBlockedReasonAsync(Guid companyId, Package package, List<DeskZoneOptionViewModel> zones)
    {
        if (await HasCurrentAsync(companyId, package.VenueId))
        {
            return "Your company already has a subscription at this venue.";
        }

        if (package.DeskCount > 0 && zones.Count == 0)
        {
            return "There are not enough free desks in one zone for this package right now.";
        }

        return null;
    }

    private async Task<List<CardOptionViewModel>> GetCompanyCardsAsync(Guid companyId)
    {
        var cards = await db.PaymentMethods
            .Where(p => p.CompanyId == companyId && !p.IsDeleted)
            .OrderByDescending(p => p.IsDefault)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();

        return cards
            .Where(p => !CardExpiry.IsExpired(p.ExpMonth, p.ExpYear))
            .Select(p => new CardOptionViewModel
            {
                Id = p.Id,
                Brand = p.Brand,
                Last4 = p.Last4,
                ExpMonth = p.ExpMonth,
                ExpYear = p.ExpYear,
                IsDefault = p.IsDefault
            })
            .ToList();
    }

    // Package hours used by the company's bookings in a subscription month
    private Task<int> GetUsedHoursAsync(Guid subscriptionId, SpaceType type, DateOnly monthStart, DateOnly monthEnd)
    {
        var from = TurkeyTime.ToUtc(monthStart, 0);
        var to = TurkeyTime.ToUtc(monthEnd, 0);
        return db.Bookings
            .Where(b => b.SubscriptionId == subscriptionId && b.Status != BookingStatus.Cancelled
                && b.Space.Type == type && b.StartAt >= from && b.StartAt < to)
            .SumAsync(b => b.CoveredHours);
    }

    private async Task NotifyAsync(Subscription subscription, Package package)
    {
        var dates = $"{subscription.StartDate:dd.MM.yyyy} - {subscription.EndDate:dd.MM.yyyy}";

        var admins = await db.CompanyMemberships
            .Where(m => m.CompanyId == subscription.CompanyId && m.EndedAt == null && m.Role == CompanyRole.Admin)
            .Select(m => m.UserId)
            .ToListAsync();
        foreach (var adminId in admins)
        {
            notificationService.Add(adminId, "Subscription started", $"{package.Name} at {package.Venue.Name}, {dates}.");
        }

        var companyName = await db.Companies.Where(c => c.Id == subscription.CompanyId).Select(c => c.Name).FirstAsync();
        var managers = await db.VenueStaff
            .Where(s => s.VenueId == subscription.VenueId && s.IsActive && s.Role == VenueStaffRole.Manager)
            .Select(s => s.UserId)
            .ToListAsync();
        foreach (var managerId in managers)
        {
            notificationService.Add(managerId, "New subscriber", $"{companyName} subscribed to {package.Name}, {dates}.");
        }
    }

    private static CompanySubscriptionItemViewModel ToCompanyItem(Subscription subscription)
    {
        return new CompanySubscriptionItemViewModel
        {
            Id = subscription.Id,
            VenueId = subscription.VenueId,
            VenueName = subscription.Venue.Name,
            PackageName = subscription.PackageName,
            Color = subscription.Package.Color,
            Price = subscription.Price,
            DurationMonths = subscription.DurationMonths,
            StartDate = subscription.StartDate,
            EndDate = subscription.EndDate,
            Status = subscription.Status,
            AutoRenew = subscription.AutoRenew,
            MeetingRoomHoursPerMonth = subscription.MeetingRoomHoursPerMonth,
            PrivateOfficeHoursPerMonth = subscription.PrivateOfficeHoursPerMonth,
            DeskCount = subscription.DeskCount
        };
    }
}
