using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Payments;
using CoWorkingHub.Services.Subscriptions;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Bookings;

public class CorporateBookingService(AppDbContext db, IDeskAllocationService deskService) : ICorporateBookingService
{
    public async Task<CompanyPaymentOption?> GetOptionAsync(Guid userId, Space space, DateOnly day)
    {
        var membership = await db.CompanyMemberships
            .Include(m => m.Company)
            .FirstOrDefaultAsync(m => m.UserId == userId && m.EndedAt == null && m.Company.ClosedAt == null);
        if (membership is null)
        {
            return null;
        }

        var subscription = await FindSubscriptionAsync(membership.CompanyId, space.VenueId, day);
        if (subscription is null)
        {
            return null;
        }

        var option = new CompanyPaymentOption
        {
            CompanyId = membership.CompanyId,
            CompanyName = membership.Company.Name,
            Subscription = subscription
        };

        if (space.Type == SpaceType.Desk)
        {
            option.IsReservedDesk = await deskService.GetReservingCompanyIdAsync(space.Id, day) == membership.CompanyId;
        }
        else
        {
            var hoursPerMonth = space.Type == SpaceType.MeetingRoom
                ? subscription.MeetingRoomHoursPerMonth
                : subscription.PrivateOfficeHoursPerMonth;
            var used = await GetUsedHoursAsync(subscription, space.Type, day);
            option.PackageHoursLeft = Math.Max(0, hoursPerMonth - used);
        }

        if (membership.MonthlySpendingLimit is not null)
        {
            var spent = await GetMonthSpendingAsync(userId, membership.CompanyId);
            option.SpendingLimitLeft = Math.Max(0, membership.MonthlySpendingLimit.Value - spent);
        }

        var cards = await db.PaymentMethods
            .Where(p => p.CompanyId == membership.CompanyId && !p.IsDeleted)
            .OrderByDescending(p => p.IsDefault)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync();
        option.Card = cards.FirstOrDefault(p => !CardExpiry.IsExpired(p.ExpMonth, p.ExpYear));

        return option;
    }

    public async Task<bool> CanBookCorporateOnlyAsync(Guid userId, Guid venueId, DateOnly day)
    {
        var companyId = await db.CompanyMemberships
            .Where(m => m.UserId == userId && m.EndedAt == null && m.Company.ClosedAt == null)
            .Select(m => (Guid?)m.CompanyId)
            .FirstOrDefaultAsync();

        return companyId is not null && await FindSubscriptionAsync(companyId.Value, venueId, day) is not null;
    }

    public async Task<decimal> GetMonthSpendingAsync(Guid userId, Guid companyId)
    {
        var today = TurkeyTime.Today;
        var monthStart = TurkeyTime.ToUtc(new DateOnly(today.Year, today.Month, 1), 0);

        return await db.Bookings
            .Where(b => b.UserId == userId && b.CompanyId == companyId && b.PaidByCompany && b.CreatedAt >= monthStart)
            .SumAsync(b => b.ChargedAmount - b.RefundedAmount);
    }

    // The company's subscription at the venue that covers the day
    private Task<Subscription?> FindSubscriptionAsync(Guid companyId, Guid venueId, DateOnly day)
    {
        return db.Subscriptions.FirstOrDefaultAsync(s => s.CompanyId == companyId && s.VenueId == venueId
            && s.StartDate <= day && s.EndDate >= day
            && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.GracePeriod
                || s.Status == SubscriptionStatus.Scheduled));
    }

    // Package hours already used in the subscription month of the day
    private Task<int> GetUsedHoursAsync(Subscription subscription, SpaceType type, DateOnly day)
    {
        var (monthStart, monthEnd) = SubscriptionMonth.Get(subscription.StartDate, day);
        var from = TurkeyTime.ToUtc(monthStart, 0);
        var to = TurkeyTime.ToUtc(monthEnd, 0);

        return db.Bookings
            .Where(b => b.SubscriptionId == subscription.Id && b.Status != BookingStatus.Cancelled
                && b.Space.Type == type && b.StartAt >= from && b.StartAt < to)
            .SumAsync(b => b.CoveredHours);
    }
}
