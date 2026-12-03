using CoWorkingHub.Data;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Reports;

public class RevenueService(AppDbContext db) : IRevenueService
{
    private const int ChartDays = 30;
    private const int PageSize = 20;

    public async Task<AdminRevenueViewModel> GetRevenueAsync(DateOnly from, DateOnly to, int page)
    {
        var (start, end) = TurkeyTime.DayRange(from, to);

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

        // The table shows one page of venues; totals and the chart use all of them
        model.TotalPages = Math.Max(1, (int)Math.Ceiling(venues.Count / (double)PageSize));
        model.Page = Math.Clamp(page, 1, model.TotalPages);
        model.PageVenues = venues
            .Skip((model.Page - 1) * PageSize)
            .Take(PageSize)
            .ToList();

        return model;
    }

    public async Task<AdminDashboardViewModel> GetDashboardAsync()
    {
        var today = TurkeyTime.Today;
        var thisMonth = TurkeyTime.StartOfMonth(today);
        var monthStart = TurkeyTime.ToUtc(thisMonth, 0);
        var lastMonthStart = TurkeyTime.ToUtc(thisMonth.AddMonths(-1), 0);
        var chartStartDay = today.AddDays(-(ChartDays - 1));
        var chartStart = TurkeyTime.ToUtc(chartStartDay, 0);
        var from = lastMonthStart < chartStart ? lastMonthStart : chartStart;

        var model = new AdminDashboardViewModel
        {
            VenueCount = await db.Venues.CountAsync(),
            LiveVenueCount = await db.Venues.CountAsync(v => v.Status == VenueStatus.Active && v.PublishedAt != null),
            OfflineVenueCount = await db.Venues.CountAsync(v => v.Status == VenueStatus.Inactive),
            SuspendedVenueCount = await db.Venues.CountAsync(v => v.Status == VenueStatus.Suspended),
            CompanyCount = await db.Companies.CountAsync(c => c.ClosedAt == null),
            CompaniesWithPackageCount = await db.Companies.CountAsync(c => c.ClosedAt == null
                && c.Subscriptions.Any(s => s.StartDate <= today && s.EndDate >= today
                    && SubscriptionStatuses.Running.Contains(s.Status))),
            PendingApplicationCount = await db.VenueApplications.CountAsync(a => a.Status == ApplicationStatus.Pending)
        };

        model.PendingApplications = await db.VenueApplications
            .Where(a => a.Status == ApplicationStatus.Pending)
            .OrderByDescending(a => a.SubmittedAt)
            .Take(3)
            .Select(a => new ApplicationListItemViewModel
            {
                Id = a.Id,
                Name = a.Name,
                City = a.City,
                SubmittedAt = a.SubmittedAt
            })
            .ToListAsync();
        foreach (var item in model.PendingApplications)
        {
            item.SubmittedAt = item.SubmittedAt is null ? null : TurkeyTime.ToLocal(item.SubmittedAt.Value);
        }

        // Same numbers as the revenue page for this month
        var revenue = await GetRevenueAsync(thisMonth, today, 1);
        model.TopVenues = revenue.Venues.Take(3).ToList();

        // Commission after refunds
        var payments = await db.Payments
            .Where(p => p.Status == PaymentStatus.Succeeded && p.CreatedAt >= from)
            .Select(p => new { p.CreatedAt, p.Type, p.CommissionAmount })
            .ToListAsync();
        var commissions = payments
            .Select(p => new { p.CreatedAt, Amount = p.Type == PaymentType.Refund ? -p.CommissionAmount : p.CommissionAmount })
            .ToList();

        model.MonthCommission = commissions.Where(p => p.CreatedAt >= monthStart).Sum(p => p.Amount);
        model.LastMonthCommission = commissions.Where(p => p.CreatedAt >= lastMonthStart && p.CreatedAt < monthStart).Sum(p => p.Amount);

        for (var day = chartStartDay; day <= today; day = day.AddDays(1))
        {
            model.ChartLabels.Add(day.ToString("d MMM"));
            model.ChartCommission.Add(commissions.Where(p => DateOnly.FromDateTime(TurkeyTime.ToLocal(p.CreatedAt)) == day).Sum(p => p.Amount));
        }

        return model;
    }
}
