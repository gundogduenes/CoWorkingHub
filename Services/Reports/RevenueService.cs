using CoWorkingHub.Data;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Reports;

public class RevenueService(AppDbContext db) : IRevenueService
{
    private const int ChartDays = 30;

    public async Task<AdminRevenueViewModel> GetRevenueAsync(DateOnly from, DateOnly to)
    {
        var start = TurkeyTime.ToUtc(from, 0);
        var end = TurkeyTime.ToUtc(to, 24);

        var payments = await db.Payments
            .Where(p => p.Status == PaymentStatus.Succeeded && p.CreatedAt >= start && p.CreatedAt < end)
            .Select(p => new
            {
                p.VenueId,
                VenueName = p.Venue.Name,
                p.Venue.City,
                p.Type,
                p.Amount,
                p.CommissionAmount
            })
            .ToListAsync();

        var venues = payments
            .GroupBy(p => new { p.VenueId, p.VenueName, p.City })
            .Select(g =>
            {
                var gross = g.Where(p => p.Type != PaymentType.Refund).Sum(p => p.Amount);
                var refunds = g.Where(p => p.Type == PaymentType.Refund).Sum(p => p.Amount);
                return new AdminRevenueVenueItemViewModel
                {
                    VenueId = g.Key.VenueId,
                    VenueName = g.Key.VenueName,
                    City = g.Key.City,
                    BookingCount = g.Count(p => p.Type == PaymentType.Booking),
                    SubscriptionCount = g.Count(p => p.Type == PaymentType.Subscription),
                    SubscriptionAmount = g.Where(p => p.Type == PaymentType.Subscription).Sum(p => p.Amount),
                    GrossAmount = gross,
                    RefundAmount = refunds,
                    NetAmount = gross - refunds,
                    CommissionAmount = g.Where(p => p.Type != PaymentType.Refund).Sum(p => p.CommissionAmount)
                        - g.Where(p => p.Type == PaymentType.Refund).Sum(p => p.CommissionAmount)
                };
            })
            .OrderByDescending(v => v.NetAmount)
            .ToList();

        var model = new AdminRevenueViewModel
        {
            From = from,
            To = to,
            GrossAmount = venues.Sum(v => v.GrossAmount),
            RefundAmount = venues.Sum(v => v.RefundAmount),
            NetAmount = venues.Sum(v => v.NetAmount),
            CommissionAmount = venues.Sum(v => v.CommissionAmount),
            BookingCount = venues.Sum(v => v.BookingCount),
            SubscriptionCount = venues.Sum(v => v.SubscriptionCount),
            SubscriptionAmount = venues.Sum(v => v.SubscriptionAmount),
            SubscriptionCommission = payments.Where(p => p.Type == PaymentType.Subscription).Sum(p => p.CommissionAmount),
            Venues = venues
        };
        model.VenueAmount = model.NetAmount - model.CommissionAmount;

        // Booking rows are after refunds; subscriptions are never refunded
        model.BookingAmount = model.NetAmount - model.SubscriptionAmount;
        model.BookingCommission = model.CommissionAmount - model.SubscriptionCommission;

        return model;
    }

    public async Task<AdminDashboardViewModel> GetDashboardAsync()
    {
        var today = TurkeyTime.Today;
        var monthStart = TurkeyTime.ToUtc(new DateOnly(today.Year, today.Month, 1), 0);
        var chartStartDay = today.AddDays(-(ChartDays - 1));
        var chartStart = TurkeyTime.ToUtc(chartStartDay, 0);
        var from = monthStart < chartStart ? monthStart : chartStart;

        var model = new AdminDashboardViewModel
        {
            LiveVenueCount = await db.Venues.CountAsync(v => v.Status == VenueStatus.Active && v.PublishedAt != null),
            PendingApplicationCount = await db.VenueApplications.CountAsync(a => a.Status == ApplicationStatus.Pending),
            UserCount = await db.Users.CountAsync(u => !u.IsSystemAdmin && u.DeletedAt == null)
        };

        // Commission after refunds
        var payments = await db.Payments
            .Where(p => p.Status == PaymentStatus.Succeeded && p.CreatedAt >= from)
            .Select(p => new { p.CreatedAt, p.Type, p.CommissionAmount })
            .ToListAsync();
        var commissions = payments
            .Select(p => new { p.CreatedAt, p.Type, Amount = p.Type == PaymentType.Refund ? -p.CommissionAmount : p.CommissionAmount })
            .ToList();

        model.MonthBookingCount = commissions.Count(p => p.Type == PaymentType.Booking && p.CreatedAt >= monthStart);
        model.MonthCommission = commissions.Where(p => p.CreatedAt >= monthStart).Sum(p => p.Amount);

        for (var day = chartStartDay; day <= today; day = day.AddDays(1))
        {
            model.ChartLabels.Add(day.ToString("dd.MM"));
            model.ChartCommission.Add(commissions.Where(p => DateOnly.FromDateTime(TurkeyTime.ToLocal(p.CreatedAt)) == day).Sum(p => p.Amount));
        }

        return model;
    }
}
