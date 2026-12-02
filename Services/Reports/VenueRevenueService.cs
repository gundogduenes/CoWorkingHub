using CoWorkingHub.Data;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Reports;

public class VenueRevenueService(AppDbContext db) : IVenueRevenueService
{
    private const int PageSize = 10;
    private const int TopSpaceCount = 5;

    public async Task<VenueRevenueViewModel> GetRevenueAsync(Guid venueId, string? period, int page)
    {
        period = period is "last-month" or "3-months" or "year" ? period : "month";
        var today = TurkeyTime.Today;
        var thisMonth = TurkeyTime.StartOfMonth(today);

        // Türkiye days, both inclusive; the previous period is the same range moved back
        var (from, to, monthsBack, previousLabel) = period switch
        {
            "last-month" => (thisMonth.AddMonths(-1), thisMonth.AddDays(-1), 1, "previous month"),
            "3-months" => (thisMonth.AddMonths(-2), today, 3, "previous 3 months"),
            "year" => (new DateOnly(today.Year, 1, 1), today, 12, "last year"),
            _ => (thisMonth, today, 1, "last month")
        };

        var model = new VenueRevenueViewModel { Period = period, PreviousLabel = previousLabel };

        var (start, end) = TurkeyTime.DayRange(from, to);
        var payments = await db.Payments
            .Where(p => p.VenueId == venueId && p.Status == PaymentStatus.Succeeded && p.CreatedAt >= start && p.CreatedAt < end)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new
            {
                p.CreatedAt,
                p.Type,
                p.Amount,
                p.CommissionAmount,
                IsPackage = p.SubscriptionId != null && p.BookingId == null,
                p.BookingId,
                SpaceId = (Guid?)p.Booking!.SpaceId,
                SpaceType = (SpaceType?)p.Booking!.Space.Type,
                PaidByCompany = p.Booking != null && p.Booking.PaidByCompany,
                TotalHours = p.Booking != null ? p.Booking.TotalHours : 0,
                CustomerName = p.Booking != null ? p.Booking.User.FirstName + " " + p.Booking.User.LastName : null,
                BookingCompanyName = p.Booking != null && p.Booking.PaidByCompany ? p.Booking.Company!.Name : null,
                PackageCompanyName = p.Subscription != null ? p.Subscription.Company.Name : null
            })
            .ToListAsync();

        var paid = payments.Where(p => p.Type != PaymentType.Refund).ToList();
        var refunds = payments.Where(p => p.Type == PaymentType.Refund).ToList();
        var bookings = paid.Where(p => !p.IsPackage).ToList();

        model.Gross = paid.Sum(p => p.Amount);
        model.Refunds = refunds.Sum(p => p.Amount);
        model.RefundCount = refunds.Count;
        model.Commission = paid.Sum(p => p.CommissionAmount) - refunds.Sum(p => p.CommissionAmount);
        model.Net = model.Gross - model.Refunds - model.Commission;

        var (previousStart, previousEnd) = TurkeyTime.DayRange(from.AddMonths(-monthsBack), to.AddMonths(-monthsBack));
        var previousGross = await db.Payments
            .Where(p => p.VenueId == venueId && p.Status == PaymentStatus.Succeeded && p.Type != PaymentType.Refund
                && p.CreatedAt >= previousStart && p.CreatedAt < previousEnd)
            .SumAsync(p => p.Amount);
        if (previousGross > 0)
        {
            model.ChangePercent = (int)Math.Round((model.Gross - previousGross) * 100 / previousGross);
        }

        // Chart: one bar per day for a month, one per month for longer periods
        var byDay = period is "month" or "last-month";
        var bucketStart = from;
        while (bucketStart <= to)
        {
            var bucketEnd = byDay ? bucketStart : bucketStart.AddMonths(1).AddDays(-1);
            var first = bucketStart;
            var last = bucketEnd;
            var inBucket = payments.Where(p =>
            {
                var day = DateOnly.FromDateTime(TurkeyTime.ToLocal(p.CreatedAt));
                return day >= first && day <= last;
            }).ToList();

            var bookingRows = inBucket.Where(p => !p.IsPackage).ToList();
            var packageRows = inBucket.Where(p => p.IsPackage).ToList();
            model.ChartLabels.Add(byDay ? bucketStart.ToString("d MMM") : bucketStart.ToString("MMM"));
            // Gross bars leave refunds out like the Gross KPI; net bars take off refunds and commission
            model.ChartBookings.Add(bookingRows.Where(p => p.Type != PaymentType.Refund).Sum(p => p.Amount));
            model.ChartPackages.Add(packageRows.Where(p => p.Type != PaymentType.Refund).Sum(p => p.Amount));
            model.ChartBookingsNet.Add(bookingRows.Sum(p => p.Type == PaymentType.Refund ? p.CommissionAmount - p.Amount : p.Amount - p.CommissionAmount));
            model.ChartPackagesNet.Add(packageRows.Sum(p => p.Type == PaymentType.Refund ? p.CommissionAmount - p.Amount : p.Amount - p.CommissionAmount));

            bucketStart = bucketEnd.AddDays(1);
        }

        model.IndividualBookings = bookings.Where(p => !p.PaidByCompany).Sum(p => p.Amount);
        model.CompanyBookings = bookings.Where(p => p.PaidByCompany).Sum(p => p.Amount);
        model.CompanyPackages = paid.Where(p => p.IsPackage).Sum(p => p.Amount);

        model.DeskRevenue = bookings.Where(p => p.SpaceType == SpaceType.Desk).Sum(p => p.Amount);
        model.MeetingRoomRevenue = bookings.Where(p => p.SpaceType == SpaceType.MeetingRoom).Sum(p => p.Amount);
        model.PrivateOfficeRevenue = bookings.Where(p => p.SpaceType == SpaceType.PrivateOffice).Sum(p => p.Amount);

        // Top spaces; desks of one pool count as one row
        var rows = await GetSpaceRowsAsync(venueId);
        model.TopSpaces = bookings
            .Where(p => p.SpaceId is not null && rows.ContainsKey(p.SpaceId.Value))
            .GroupBy(p => rows[p.SpaceId!.Value])
            .Select(g => new VenueRevenueSpaceViewModel
            {
                Name = g.Key.Name,
                ZoneName = g.Key.ZoneName,
                Type = g.Key.Type,
                BookingCount = g.Select(p => p.BookingId).Distinct().Count(),
                Hours = g.Sum(p => p.TotalHours),
                Revenue = g.Sum(p => p.Amount)
            })
            .OrderByDescending(s => s.Revenue)
            .Take(TopSpaceCount)
            .ToList();

        model.PaymentCount = payments.Count;
        model.TotalPages = Math.Max(1, (int)Math.Ceiling(payments.Count / (double)PageSize));
        model.Page = Math.Clamp(page, 1, model.TotalPages);
        model.Payments = payments
            .Skip((model.Page - 1) * PageSize)
            .Take(PageSize)
            .Select(p =>
            {
                var sign = p.Type == PaymentType.Refund ? -1 : 1;
                return new VenueRevenuePaymentViewModel
                {
                    Date = TurkeyTime.ToLocal(p.CreatedAt),
                    Name = (p.IsPackage ? p.PackageCompanyName : p.CustomerName) ?? string.Empty,
                    CompanyName = p.IsPackage ? null : p.BookingCompanyName,
                    Type = p.Type == PaymentType.Refund ? "Refund" : p.IsPackage ? "Package" : "Booking",
                    Paid = sign * p.Amount,
                    Commission = sign * p.CommissionAmount,
                    Net = sign * (p.Amount - p.CommissionAmount)
                };
            })
            .ToList();

        return model;
    }

    // Each space of the venue with its row: desks with the same settings in a zone share one row
    private async Task<Dictionary<Guid, (string Name, string? ZoneName, SpaceType Type)>> GetSpaceRowsAsync(Guid venueId)
    {
        var spaces = await db.Spaces
            .Where(s => s.VenueId == venueId)
            .OrderBy(s => s.PositionIndex)
            .ThenBy(s => s.CreatedAt)
            .Select(s => new
            {
                s.Id, s.Name, s.Type, s.ZoneId, ZoneName = s.Zone != null ? s.Zone.Name : null,
                s.IsDeleted, s.HourlyPrice, s.Capacity, s.Access, s.MinBookingHours, s.MaxBookingHours
            })
            .ToListAsync();

        var rows = new Dictionary<Guid, (string, string?, SpaceType)>();
        foreach (var space in spaces.Where(s => s.Type != SpaceType.Desk || s.IsDeleted))
        {
            rows[space.Id] = (space.Name, space.ZoneName, space.Type);
        }

        var pools = spaces
            .Where(s => s.Type == SpaceType.Desk && !s.IsDeleted)
            .GroupBy(s => new { s.ZoneId, s.HourlyPrice, s.Capacity, s.Access, s.MinBookingHours, s.MaxBookingHours });
        foreach (var pool in pools)
        {
            var desks = pool.ToList();
            var name = desks.Count == 1 ? desks[0].Name : $"{desks[0].Name} - {desks[^1].Name}";
            foreach (var desk in desks)
            {
                rows[desk.Id] = (name, desk.ZoneName, SpaceType.Desk);
            }
        }

        return rows;
    }
}
