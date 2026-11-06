using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Notifications;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Bookings;

public class VenueBookingService(
    AppDbContext db,
    INotificationService notificationService,
    IDeskAllocationService deskService) : IVenueBookingService
{
    private const int PageSize = 20;
    private const int ChartDays = 30;

    public async Task<VenueBookingsViewModel> GetListAsync(Guid venueId, bool isManager, string? tab, DateOnly? date, Guid? spaceId, int page)
    {
        var now = DateTime.UtcNow;
        var bookings = db.Bookings.Where(b => b.VenueId == venueId);

        if (date is not null)
        {
            var dayStart = TurkeyTime.ToUtc(date.Value, 0);
            var dayEnd = TurkeyTime.ToUtc(date.Value, 24);
            bookings = bookings.Where(b => b.StartAt >= dayStart && b.StartAt < dayEnd);
        }

        if (spaceId is not null)
        {
            bookings = bookings.Where(b => b.SpaceId == spaceId);
        }

        var upcoming = bookings.Where(b => b.Status == BookingStatus.Confirmed && b.EndAt > now);
        var past = bookings.Where(b => b.Status == BookingStatus.Completed || (b.Status == BookingStatus.Confirmed && b.EndAt <= now));
        var cancelled = bookings.Where(b => b.Status == BookingStatus.Cancelled);

        tab = tab is "past" or "cancelled" ? tab : "upcoming";
        var query = tab switch
        {
            "past" => past.OrderByDescending(b => b.StartAt),
            "cancelled" => cancelled.OrderByDescending(b => b.CancelledAt),
            _ => upcoming.OrderBy(b => b.StartAt)
        };

        var model = new VenueBookingsViewModel
        {
            Tab = tab,
            UpcomingCount = await upcoming.CountAsync(),
            PastCount = await past.CountAsync(),
            CancelledCount = await cancelled.CountAsync(),
            Date = date,
            SpaceId = spaceId,
            IsManager = isManager
        };

        var count = tab switch
        {
            "past" => model.PastCount,
            "cancelled" => model.CancelledCount,
            _ => model.UpcomingCount
        };
        model.TotalPages = Math.Max(1, (count + PageSize - 1) / PageSize);
        model.Page = Math.Clamp(page, 1, model.TotalPages);

        var items = await query
            .Skip((model.Page - 1) * PageSize)
            .Take(PageSize)
            .Select(b => new
            {
                b.Id,
                b.User.FirstName,
                b.User.LastName,
                b.User.Email,
                CompanyName = b.PaidByCompany && b.Company != null ? b.Company.Name : null,
                SpaceName = b.Space.Name,
                ZoneName = b.Space.Zone != null ? b.Space.Zone.Name : null,
                SpaceType = b.Space.Type,
                b.StartAt,
                b.TotalHours,
                b.ChargedAmount,
                b.RefundedAmount,
                b.Status,
                b.CancelReason,
                b.CancelledAt,
                b.EndAt,
                TransferredFromSpaceName = b.TransferredFromSpace != null ? b.TransferredFromSpace.Name : null
            })
            .ToListAsync();

        foreach (var b in items)
        {
            var start = TurkeyTime.ToLocal(b.StartAt);
            model.Items.Add(new VenueBookingItemViewModel
            {
                Id = b.Id,
                CustomerName = $"{b.FirstName} {b.LastName}",
                CustomerEmail = b.Email,
                CompanyName = b.CompanyName,
                SpaceName = b.SpaceName,
                ZoneName = b.ZoneName,
                SpaceType = b.SpaceType,
                Date = DateOnly.FromDateTime(start),
                StartHour = start.Hour,
                EndHour = start.Hour + b.TotalHours,
                TotalHours = b.TotalHours,
                ChargedAmount = b.ChargedAmount,
                RefundedAmount = b.RefundedAmount,
                Status = b.Status,
                CancelReason = b.CancelReason,
                CancelledAt = b.CancelledAt is null ? null : TurkeyTime.ToLocal(b.CancelledAt.Value),
                CanCancel = isManager && b.Status == BookingStatus.Confirmed && b.StartAt > now,
                CanTransfer = b.Status == BookingStatus.Confirmed && b.EndAt > now,
                TransferredFromSpaceName = b.TransferredFromSpaceName
            });
        }

        model.Spaces = await db.Spaces
            .Where(s => s.VenueId == venueId && !s.IsDeleted)
            .OrderBy(s => s.Zone != null ? s.Zone.SortOrder : int.MaxValue)
            .ThenBy(s => s.PositionIndex)
            .Select(s => new SpaceOptionViewModel
            {
                Id = s.Id,
                Name = s.Name,
                ZoneName = s.Zone != null ? s.Zone.Name : null
            })
            .ToListAsync();

        return model;
    }

    public async Task<List<SpaceOptionViewModel>?> GetTransferOptionsAsync(Guid venueId, Guid bookingId)
    {
        var now = DateTime.UtcNow;
        var booking = await db.Bookings
            .Include(b => b.Space)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.VenueId == venueId);
        if (booking is null || booking.Status != BookingStatus.Confirmed || booking.EndAt <= now)
        {
            return null;
        }

        var options = await db.Spaces
            .Where(s => s.VenueId == venueId && !s.IsDeleted && s.Status == SpaceStatus.Active
                && s.Type == booking.Space.Type && s.Id != booking.SpaceId
                && !db.Bookings.Any(b => b.SpaceId == s.Id && b.Status != BookingStatus.Cancelled
                    && b.StartAt < booking.EndAt && b.EndAt > booking.StartAt))
            .OrderBy(s => s.Zone != null ? s.Zone.SortOrder : int.MaxValue)
            .ThenBy(s => s.PositionIndex)
            .Select(s => new SpaceOptionViewModel
            {
                Id = s.Id,
                Name = s.Name,
                ZoneName = s.Zone != null ? s.Zone.Name : null
            })
            .ToListAsync();

        // Desks reserved for another company are skipped
        var result = new List<SpaceOptionViewModel>();
        foreach (var option in options)
        {
            if (await CanMoveToAsync(booking, option.Id))
            {
                result.Add(option);
            }
        }

        return result;
    }

    public async Task<ServiceResult> TransferAsync(Guid venueId, Guid bookingId, Guid targetSpaceId)
    {
        var booking = await db.Bookings
            .Include(b => b.Space)
            .Include(b => b.Venue)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.VenueId == venueId);
        if (booking is null)
        {
            return ServiceResult.Fail("Booking not found.");
        }

        if (booking.Status != BookingStatus.Confirmed || booking.EndAt <= DateTime.UtcNow)
        {
            return ServiceResult.Fail("Only upcoming or ongoing bookings can be moved.");
        }

        var target = await db.Spaces.FirstOrDefaultAsync(s => s.Id == targetSpaceId && s.VenueId == venueId
            && !s.IsDeleted && s.Status == SpaceStatus.Active);
        if (target is null || target.Id == booking.SpaceId || target.Type != booking.Space.Type)
        {
            return ServiceResult.Fail("Please choose an active space of the same type.");
        }

        if (!await CanMoveToAsync(booking, target.Id))
        {
            return ServiceResult.Fail("This desk is reserved for a company on that day.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync();

        // Same lock as a new booking, so the space can't be booked at the same time
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM \"Spaces\" WHERE \"Id\" = {target.Id} FOR UPDATE");

        var isTaken = await db.Bookings.AnyAsync(b => b.SpaceId == target.Id && b.Status != BookingStatus.Cancelled
            && b.StartAt < booking.EndAt && b.EndAt > booking.StartAt);
        if (isTaken)
        {
            return ServiceResult.Fail("This space is not free at that time.");
        }

        var oldName = booking.Space.Name;
        booking.TransferredFromSpaceId = booking.SpaceId;
        booking.SpaceId = target.Id;

        var start = TurkeyTime.ToLocal(booking.StartAt);
        notificationService.Add(booking.UserId, "Your booking was moved",
            $"{oldName} → {target.Name} at {booking.Venue.Name} on {start:dd.MM.yyyy HH:mm}.");

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult.Success();
    }

    public async Task AddDashboardStatsAsync(VenueDashboardViewModel model, Guid venueId)
    {
        var now = DateTime.UtcNow;
        var today = TurkeyTime.Today;
        var todayStart = TurkeyTime.ToUtc(today, 0);
        var todayEnd = TurkeyTime.ToUtc(today, 24);
        var monthStart = TurkeyTime.ToUtc(new DateOnly(today.Year, today.Month, 1), 0);
        var chartStartDay = today.AddDays(-(ChartDays - 1));
        var chartStart = TurkeyTime.ToUtc(chartStartDay, 0);

        var active = db.Bookings.Where(b => b.VenueId == venueId && b.Status != BookingStatus.Cancelled);
        model.TodayBookingCount = await active.CountAsync(b => b.StartAt >= todayStart && b.StartAt < todayEnd);
        model.InsideNowCount = await db.CheckIns.CountAsync(c => c.VenueId == venueId && c.CheckedOutAt == null);
        model.ActiveSubscriberCount = await db.Subscriptions
            .Where(s => s.VenueId == venueId && s.StartDate <= today && s.EndDate >= today
                && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.GracePeriod))
            .Select(s => s.CompanyId)
            .Distinct()
            .CountAsync();
        model.UpcomingBookingCount = await active.CountAsync(b => b.Status == BookingStatus.Confirmed && b.EndAt > now);
        model.MonthBookingCount = await active.CountAsync(b => b.CreatedAt >= monthStart);

        model.BookableSpaceCount = await db.Spaces.CountAsync(s => s.VenueId == venueId && !s.IsDeleted && s.Status == SpaceStatus.Active);
        model.BusyNowCount = await active
            .Where(b => b.StartAt <= now && b.EndAt > now)
            .Select(b => b.SpaceId)
            .Distinct()
            .CountAsync();

        var todayBookings = await active
            .Where(b => b.StartAt >= todayStart && b.StartAt < todayEnd)
            .OrderBy(b => b.StartAt)
            .Select(b => new { b.StartAt, b.EndAt, b.TotalHours, b.User.FirstName, b.User.LastName, SpaceName = b.Space.Name })
            .ToListAsync();
        model.TodayBookings = todayBookings
            .Select(b =>
            {
                var startHour = TurkeyTime.ToLocal(b.StartAt).Hour;
                return new TodayBookingViewModel
                {
                    StartHour = startHour,
                    EndHour = startHour + b.TotalHours,
                    CustomerName = $"{b.FirstName} {b.LastName}",
                    SpaceName = b.SpaceName,
                    IsNow = b.StartAt <= now && b.EndAt > now
                };
            })
            .ToList();

        // Booked hours today / open hours of all bookable spaces
        var hours = await db.WorkingHours.FirstOrDefaultAsync(w => w.VenueId == venueId && w.DayOfWeek == today.DayOfWeek);
        if (hours is not null && !hours.IsClosed && model.BookableSpaceCount > 0)
        {
            var close = hours.CloseTime == new TimeOnly(23, 59, 59) ? 24 : hours.CloseTime.Hour;
            var openHours = close - hours.OpenTime.Hour;
            var bookedHours = todayBookings.Sum(b => b.TotalHours);
            if (openHours > 0)
            {
                model.TodayOccupancyPercent = Math.Min(100, (int)Math.Round(100.0 * bookedHours / (openHours * model.BookableSpaceCount)));
            }
        }

        var payments = await GetNetPaymentsAsync(venueId, monthStart < chartStart ? monthStart : chartStart);
        model.MonthRevenue = payments.Where(p => p.CreatedAt >= monthStart).Sum(p => p.Amount);

        var bookingDays = await db.Bookings
            .Where(b => b.VenueId == venueId && b.CreatedAt >= chartStart)
            .Select(b => b.CreatedAt)
            .ToListAsync();

        for (var day = chartStartDay; day <= today; day = day.AddDays(1))
        {
            model.ChartLabels.Add(day.ToString("dd.MM"));
            model.ChartBookings.Add(bookingDays.Count(d => DateOnly.FromDateTime(TurkeyTime.ToLocal(d)) == day));
            model.ChartRevenue.Add(payments.Where(p => DateOnly.FromDateTime(TurkeyTime.ToLocal(p.CreatedAt)) == day).Sum(p => p.Amount));
        }
    }

    // Booking payments as plus, refunds as minus
    private async Task<List<(DateTime CreatedAt, decimal Amount)>> GetNetPaymentsAsync(Guid venueId, DateTime from)
    {
        var payments = await db.Payments
            .Where(p => p.VenueId == venueId && p.Status == PaymentStatus.Succeeded && p.CreatedAt >= from
                && (p.Type == PaymentType.Booking || p.Type == PaymentType.Refund))
            .Select(p => new { p.CreatedAt, p.Type, p.Amount })
            .ToListAsync();

        return payments
            .Select(p => (p.CreatedAt, p.Type == PaymentType.Refund ? -p.Amount : p.Amount))
            .ToList();
    }

    // A desk reserved for a company takes only that company's bookings
    private async Task<bool> CanMoveToAsync(Booking booking, Guid spaceId)
    {
        if (booking.Space.Type != SpaceType.Desk)
        {
            return true;
        }

        var day = DateOnly.FromDateTime(TurkeyTime.ToLocal(booking.StartAt));
        var companyId = await deskService.GetReservingCompanyIdAsync(spaceId, day);
        return companyId is null || companyId == booking.CompanyId;
    }
}
