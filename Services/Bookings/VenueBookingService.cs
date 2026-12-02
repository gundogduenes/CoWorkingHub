using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Kiosks;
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

    public async Task<VenueBookingsViewModel> GetListAsync(Guid venueId, bool isManager, string? tab, DateOnly? date, string? query, int page)
    {
        var now = DateTime.UtcNow;
        var bookings = db.Bookings.Where(b => b.VenueId == venueId);

        if (date is not null)
        {
            var (dayStart, dayEnd) = TurkeyTime.DayRange(date.Value);
            bookings = bookings.Where(b => b.StartAt >= dayStart && b.StartAt < dayEnd);
        }

        // Customer name, email or space name
        if (!string.IsNullOrWhiteSpace(query))
        {
            var text = $"%{query.Trim()}%";
            bookings = bookings.Where(b => EF.Functions.ILike(b.User.FirstName + " " + b.User.LastName, text)
                || EF.Functions.ILike(b.User.Email, text)
                || EF.Functions.ILike(b.Space.Name, text));
        }

        var upcoming = bookings.Where(b => b.Status == BookingStatus.Confirmed && b.EndAt > now);
        var past = bookings.Where(b => b.Status == BookingStatus.Completed || (b.Status == BookingStatus.Confirmed && b.EndAt <= now));
        var cancelled = bookings.Where(b => b.Status == BookingStatus.Cancelled);

        tab = tab is "past" or "cancelled" ? tab : "upcoming";
        var list = tab switch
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
            Query = query?.Trim(),
            IsManager = isManager
        };

        var count = tab switch
        {
            "past" => model.PastCount,
            "cancelled" => model.CancelledCount,
            _ => model.UpcomingCount
        };
        model.TotalPages = Math.Max(1, (int)Math.Ceiling(count / (double)PageSize));
        model.Page = Math.Clamp(page, 1, model.TotalPages);

        var items = await list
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
                b.RentalMonths,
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
                RentalMonths = b.RentalMonths,
                RentalEndDate = b.RentalMonths is null ? null : DateOnly.FromDateTime(TurkeyTime.ToLocal(b.EndAt)).AddDays(-1),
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

        var spaces = await FindFreeSpacesAsync(booking);
        return spaces
            .Select(s => new SpaceOptionViewModel { Id = s.Id, Name = s.Name, ZoneName = s.Zone?.Name })
            .ToList();
    }

    public async Task<ServiceResult> TransferAsync(Guid venueId, Guid staffUserId, Guid bookingId, Guid targetSpaceId)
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

        await using var transaction = await db.Database.BeginTransactionAsync();

        // Same lock as a new booking, so the space can't be booked at the same time
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM \"Spaces\" WHERE \"Id\" = {target.Id} FOR UPDATE");

        var isTaken = await db.Bookings.AnyAsync(b => b.SpaceId == target.Id && b.Status != BookingStatus.Cancelled
            && b.StartAt < booking.EndAt && b.EndAt > booking.StartAt);
        if (isTaken)
        {
            return ServiceResult.Fail("This space is not free at that time.");
        }

        if (!await CanMoveToAsync(booking, target.Id))
        {
            return ServiceResult.Fail("This space is reserved for a company at that time.");
        }

        Move(booking, target, staffUserId);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> MoveAllAsync(Guid spaceId, Guid staffUserId)
    {
        var now = DateTime.UtcNow;
        var bookings = await db.Bookings
            .Include(b => b.Space)
            .Include(b => b.Venue)
            .Where(b => b.SpaceId == spaceId && b.Status == BookingStatus.Confirmed && b.EndAt > now)
            .OrderBy(b => b.StartAt)
            .ToListAsync();

        // Every booking needs a new space before any of them is moved
        var targets = new Dictionary<Booking, Space>();
        foreach (var booking in bookings)
        {
            // Big enough for the booking; the same zone first, then the closest size
            var target = (await FindFreeSpacesAsync(booking))
                .Where(s => s.Capacity >= booking.Space.Capacity)
                .OrderByDescending(s => s.ZoneId == booking.Space.ZoneId)
                .ThenBy(s => s.Capacity)
                .FirstOrDefault();
            if (target is null)
            {
                var start = TurkeyTime.ToLocal(booking.StartAt);
                return ServiceResult.Fail($"The booking on {start:dd.MM.yyyy HH:mm} can't be moved because no suitable space of the same type is free. Move or cancel it on the Bookings page first.");
            }

            targets[booking] = target;
        }

        foreach (var (booking, target) in targets)
        {
            Move(booking, target, staffUserId);
        }

        return ServiceResult.Success();
    }

    public async Task<VenueBookingDetailsViewModel?> GetDetailsAsync(Guid venueId, Guid bookingId)
    {
        var booking = await db.Bookings
            .AsNoTracking()
            .Include(b => b.User)
            .Include(b => b.Space).ThenInclude(s => s.Zone)
            .Include(b => b.Company)
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.VenueId == venueId);
        if (booking is null)
        {
            return null;
        }

        var activities = await db.BookingActivities
            .AsNoTracking()
            .Include(a => a.KioskDevice)
            .Include(a => a.StaffUser)
            .Where(a => a.BookingId == booking.Id)
            .OrderBy(a => a.CreatedAt)
            .ToListAsync();

        var checkIns = await db.CheckIns
            .AsNoTracking()
            .Include(c => c.KioskDevice)
            .Where(c => c.BookingId == booking.Id)
            .OrderBy(c => c.CheckedInAt)
            .ToListAsync();

        var model = new VenueBookingDetailsViewModel
        {
            CustomerName = booking.User.FirstName + " " + booking.User.LastName,
            CustomerEmail = booking.User.Email,
            SpaceName = booking.Space.Name,
            ZoneName = booking.Space.Zone?.Name,
            SpaceType = booking.Space.Type,
            StartAt = TurkeyTime.ToLocal(booking.StartAt),
            EndAt = TurkeyTime.ToLocal(booking.EndAt),
            TotalHours = booking.TotalHours,
            CompanyName = booking.Company?.Name,
            ChargedAmount = booking.ChargedAmount,
            RefundedAmount = booking.RefundedAmount,
            CoveredHours = booking.CoveredHours,
            Status = booking.Status,
            HasCheckIn = checkIns.Count > 0
        };

        // Time inside and on break, from all check-ins
        var now = DateTime.UtcNow;
        foreach (var checkIn in checkIns)
        {
            var breakMinutes = checkIn.TotalBreakMinutes;
            if (checkIn.BreakStartedAt is not null)
            {
                breakMinutes += (int)(now - checkIn.BreakStartedAt.Value).TotalMinutes;
            }

            var end = checkIn.CheckedOutAt ?? now;
            model.BreakMinutes += breakMinutes;
            model.InsideMinutes += Math.Max(0, (int)(end - checkIn.CheckedInAt).TotalMinutes - breakMinutes);
        }

        model.Activities.Add(new BookingActivityItemViewModel
        {
            At = TurkeyTime.ToLocal(booking.CreatedAt),
            Title = "Booked",
            Icon = "bi-calendar-plus",
            Detail = booking.Company?.Name ?? "Paid by card"
        });

        foreach (var activity in activities)
        {
            var (title, icon) = activity.Type switch
            {
                BookingActivityType.CheckedIn => ("Checked in", "bi-box-arrow-in-right"),
                BookingActivityType.BreakStarted => ("Break started", "bi-cup-hot"),
                BookingActivityType.BreakEnded => ("Back from break", "bi-arrow-return-left"),
                BookingActivityType.CheckedOut => ("Checked out", "bi-box-arrow-right"),
                BookingActivityType.AutoCheckedOut => ("Checked out automatically", "bi-clock"),
                _ => ("Moved", "bi-arrow-left-right")
            };

            // For example "45 min · Kiosk 1" or "Desk 101 → Desk 104 · by Ayşe Kaya"
            var details = new List<string>();
            if (activity.Note is not null)
            {
                details.Add(activity.Note);
            }
            if (activity.KioskDevice is not null)
            {
                details.Add(activity.KioskDevice.Name);
            }
            if (activity.StaffUser is not null)
            {
                details.Add("by " + activity.StaffUser.FirstName + " " + activity.StaffUser.LastName);
            }

            model.Activities.Add(new BookingActivityItemViewModel
            {
                At = TurkeyTime.ToLocal(activity.CreatedAt),
                Title = title,
                Icon = icon,
                Detail = details.Count > 0 ? string.Join(" · ", details) : null
            });
        }

        // Older check-ins were saved before the timeline existed
        if (!activities.Any(a => a.Type == BookingActivityType.CheckedIn))
        {
            foreach (var checkIn in checkIns)
            {
                model.Activities.Add(new BookingActivityItemViewModel
                {
                    At = TurkeyTime.ToLocal(checkIn.CheckedInAt),
                    Title = "Checked in",
                    Icon = "bi-box-arrow-in-right",
                    Detail = checkIn.KioskDevice.Name
                });

                if (checkIn.CheckedOutAt is not null)
                {
                    model.Activities.Add(new BookingActivityItemViewModel
                    {
                        At = TurkeyTime.ToLocal(checkIn.CheckedOutAt.Value),
                        Title = checkIn.AutoCheckedOut ? "Checked out automatically" : "Checked out",
                        Icon = checkIn.AutoCheckedOut ? "bi-clock" : "bi-box-arrow-right",
                        Detail = checkIn.TotalBreakMinutes > 0 ? $"{checkIn.TotalBreakMinutes} min break in total" : null
                    });
                }
            }
        }

        if (booking.CancelledAt is not null)
        {
            model.Activities.Add(new BookingActivityItemViewModel
            {
                At = TurkeyTime.ToLocal(booking.CancelledAt.Value),
                Title = "Cancelled",
                Icon = "bi-x-circle",
                Detail = booking.CancelReason
            });
        }

        model.Activities = model.Activities.OrderBy(a => a.At).ToList();
        return model;
    }

    public async Task AddDashboardStatsAsync(VenueDashboardViewModel model, Guid venueId)
    {
        var now = DateTime.UtcNow;
        var today = TurkeyTime.Today;
        var (todayStart, todayEnd) = TurkeyTime.DayRange(today);
        var monthStart = TurkeyTime.ToUtc(TurkeyTime.StartOfMonth(today), 0);
        var chartStartDay = today.AddDays(-(ChartDays - 1));
        var chartStart = TurkeyTime.ToUtc(chartStartDay, 0);

        var active = db.Bookings.Where(b => b.VenueId == venueId && b.Status != BookingStatus.Cancelled);
        model.TodayBookingCount = await active.CountAsync(b => b.StartAt >= todayStart && b.StartAt < todayEnd);
        model.InsideNowCount = await db.CheckIns.CountAsync(c => c.VenueId == venueId && c.CheckedOutAt == null);
        model.OnBreakCount = await db.CheckIns.CountAsync(c => c.VenueId == venueId && c.CheckedOutAt == null && c.BreakStartedAt != null);
        model.ActiveSubscriberCount = await db.Subscriptions
            .Where(s => s.VenueId == venueId && s.StartDate <= today && s.EndDate >= today
                && SubscriptionStatuses.Running.Contains(s.Status))
            .Select(s => s.CompanyId)
            .Distinct()
            .CountAsync();
        model.UpcomingBookingCount = await active.CountAsync(b => b.Status == BookingStatus.Confirmed && b.EndAt > now);
        model.MonthBookingCount = await active.CountAsync(b => b.CreatedAt >= monthStart);

        model.BookableSpaceCount = await db.Spaces.CountAsync(s => s.VenueId == venueId && !s.IsDeleted && s.Status == SpaceStatus.Active);
        var currentBookings = await active
            .Where(b => b.StartAt <= now && b.EndAt > now)
            .Select(b => new DashboardBookingNow
            {
                SpaceId = b.SpaceId,
                CustomerName = b.User.FirstName + " " + b.User.LastName,
                StartAt = b.StartAt,
                EndAt = b.EndAt
            })
            .ToListAsync();
        model.BusyNowCount = currentBookings.Select(b => b.SpaceId).Distinct().Count();
        model.SpaceZones = await GetSpaceZonesAsync(venueId, currentBookings);

        var kiosks = await db.KioskDevices
            .Where(k => k.VenueId == venueId && k.Status == KioskStatus.Active)
            .OrderBy(k => k.CreatedAt)
            .Select(k => new { k.Name, k.LastSeenAt })
            .ToListAsync();
        model.Kiosks = kiosks
            .Select(k => new DashboardKioskViewModel
            {
                Name = k.Name,
                LastSeenAt = k.LastSeenAt,
                IsOnline = k.LastSeenAt > now - KioskService.OnlineTime
            })
            .ToList();

        // Office rentals run for months, so only hourly bookings are on the day plan
        var todayBookings = await active
            .Where(b => b.StartAt >= todayStart && b.StartAt < todayEnd && b.RentalMonths == null)
            .OrderBy(b => b.StartAt)
            .Select(b => new
            {
                b.Id,
                b.StartAt,
                b.EndAt,
                b.TotalHours,
                b.User.FirstName,
                b.User.LastName,
                SpaceName = b.Space.Name,
                SpaceType = b.Space.Type,
                CompanyName = b.Company == null ? null : b.Company.Name
            })
            .ToListAsync();

        // Latest check-in of each booking
        var bookingIds = todayBookings.Select(b => b.Id).ToList();
        var checkIns = (await db.CheckIns
            .Where(c => c.BookingId != null && bookingIds.Contains(c.BookingId.Value))
            .ToListAsync())
            .GroupBy(c => c.BookingId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.CheckedInAt).First());

        model.TodayBookings = todayBookings
            .Select(b =>
            {
                var startHour = TurkeyTime.ToLocal(b.StartAt).Hour;
                var checkIn = checkIns.GetValueOrDefault(b.Id);
                return new TodayBookingViewModel
                {
                    StartHour = startHour,
                    EndHour = startHour + b.TotalHours,
                    CustomerName = $"{b.FirstName} {b.LastName}",
                    SpaceName = b.SpaceName,
                    SpaceType = b.SpaceType,
                    IsNow = b.StartAt <= now && b.EndAt > now,
                    CompanyName = b.CompanyName,
                    IsInside = checkIn is not null && checkIn.IsInside,
                    IsOnBreak = checkIn is not null && checkIn.IsOnBreak,
                    IsCheckedOut = checkIn is not null && checkIn.CheckedOutAt is not null
                };
            })
            .ToList();

        // Booked hours today / open hours of all bookable spaces
        var hours = await db.WorkingHours.FirstOrDefaultAsync(w => w.VenueId == venueId && w.DayOfWeek == today.DayOfWeek);
        if (hours is not null && !hours.IsClosed)
        {
            model.TodayHours = $"{hours.OpenTime:HH:mm} - {WorkingHourTime.Text(hours.CloseTime)}";
        }

        if (hours is not null && !hours.IsClosed && model.BookableSpaceCount > 0)
        {
            var openHours = WorkingHourTime.ToHour(hours.CloseTime) - hours.OpenTime.Hour;
            var bookedHours = todayBookings.Sum(b => b.TotalHours);
            if (openHours > 0)
            {
                model.TodayOccupancyPercent = Math.Min(100, (int)Math.Round(100.0 * bookedHours / (openHours * model.BookableSpaceCount)));
            }
        }

        // Same rule as the Revenue page: gross is before refunds and commission, net is after both
        var payments = await GetNetPaymentsAsync(venueId, monthStart < chartStart ? monthStart : chartStart);
        var monthPayments = payments.Where(p => p.CreatedAt >= monthStart).ToList();
        model.MonthRevenue = monthPayments.Where(p => !p.IsRefund).Sum(p => p.Amount);
        model.MonthRevenueAfterCommission = monthPayments.Sum(p => p.Amount - p.Commission);

        var bookingDays = await db.Bookings
            .Where(b => b.VenueId == venueId && b.CreatedAt >= chartStart)
            .Select(b => b.CreatedAt)
            .ToListAsync();

        for (var day = chartStartDay; day <= today; day = day.AddDays(1))
        {
            model.ChartLabels.Add(day.ToString("d MMM"));
            model.ChartBookings.Add(bookingDays.Count(d => DateOnly.FromDateTime(TurkeyTime.ToLocal(d)) == day));
            var dayPayments = payments.Where(p => DateOnly.FromDateTime(TurkeyTime.ToLocal(p.CreatedAt)) == day).ToList();
            model.ChartRevenue.Add(dayPayments.Where(p => !p.IsRefund).Sum(p => p.Amount));
            model.ChartRevenueAfterCommission.Add(dayPayments.Sum(p => p.Amount - p.Commission));
        }
    }

    // Spaces by zone with their state now; spaces without a zone come last
    private async Task<List<DashboardZoneViewModel>> GetSpaceZonesAsync(Guid venueId, List<DashboardBookingNow> currentBookings)
    {
        var zones = await db.Zones
            .Where(z => z.VenueId == venueId)
            .OrderBy(z => z.SortOrder)
            .ThenBy(z => z.CreatedAt)
            .Select(z => new { z.Id, z.Name })
            .ToListAsync();

        var spaces = await db.Spaces
            .Where(s => s.VenueId == venueId && !s.IsDeleted)
            .OrderBy(s => s.PositionIndex)
            .ThenBy(s => s.CreatedAt)
            .Select(s => new { s.Id, s.ZoneId, s.Name, s.Type, s.Status, s.StatusNote })
            .ToListAsync();

        var items = new List<(Guid? ZoneId, DashboardSpaceViewModel Item)>();
        foreach (var s in spaces)
        {
            var booking = currentBookings.FirstOrDefault(b => b.SpaceId == s.Id);
            var item = new DashboardSpaceViewModel
            {
                Name = s.Name,
                Type = s.Type,
                IsBusy = booking is not null,
                IsMaintenance = s.Status == SpaceStatus.Maintenance,
                StatusNote = s.Status == SpaceStatus.Maintenance ? s.StatusNote : null
            };
            if (booking is not null)
            {
                item.BookingCustomerName = booking.CustomerName;
                item.BookingStartAt = TurkeyTime.ToLocal(booking.StartAt);
                item.BookingEndAt = TurkeyTime.ToLocal(booking.EndAt);
            }
            items.Add((s.ZoneId, item));
        }

        var result = zones
            .Select(z => new DashboardZoneViewModel
            {
                Id = z.Id,
                Name = z.Name,
                Spaces = items.Where(i => i.ZoneId == z.Id).Select(i => i.Item).ToList()
            })
            .ToList();

        var withoutZone = items.Where(i => i.ZoneId is null).Select(i => i.Item).ToList();
        if (withoutZone.Count > 0)
        {
            result.Add(new DashboardZoneViewModel { Name = "No zone", Spaces = withoutZone });
        }

        return result;
    }

    // Booking and package payments as plus, refunds as minus (with their commission)
    private async Task<List<(DateTime CreatedAt, decimal Amount, decimal Commission, bool IsRefund)>> GetNetPaymentsAsync(Guid venueId, DateTime from)
    {
        var payments = await db.Payments
            .Where(p => p.VenueId == venueId && p.Status == PaymentStatus.Succeeded && p.CreatedAt >= from
                && (p.Type == PaymentType.Booking || p.Type == PaymentType.Subscription || p.Type == PaymentType.Refund))
            .Select(p => new { p.CreatedAt, p.Type, p.Amount, p.CommissionAmount })
            .ToListAsync();

        return payments
            .Select(p => p.Type == PaymentType.Refund
                ? (p.CreatedAt, -p.Amount, -p.CommissionAmount, true)
                : (p.CreatedAt, p.Amount, p.CommissionAmount, false))
            .ToList();
    }

    // Active spaces of the same type that are free for the whole booking
    private async Task<List<Space>> FindFreeSpacesAsync(Booking booking)
    {
        var spaces = await db.Spaces
            .Include(s => s.Zone)
            .Where(s => s.VenueId == booking.VenueId && !s.IsDeleted && s.Status == SpaceStatus.Active
                && s.Type == booking.Space.Type && s.Id != booking.SpaceId
                && !db.Bookings.Any(b => b.SpaceId == s.Id && b.Status != BookingStatus.Cancelled
                    && b.StartAt < booking.EndAt && b.EndAt > booking.StartAt))
            .OrderBy(s => s.Zone != null ? s.Zone.SortOrder : int.MaxValue)
            .ThenBy(s => s.PositionIndex)
            .ToListAsync();

        // Desks and offices reserved for a company are skipped
        var result = new List<Space>();
        foreach (var space in spaces)
        {
            if (await CanMoveToAsync(booking, space.Id))
            {
                result.Add(space);
            }
        }

        return result;
    }

    // Changes the space, adds the step to the timeline and tells the customer
    private void Move(Booking booking, Space target, Guid staffUserId)
    {
        var oldName = booking.Space.Name;
        booking.TransferredFromSpaceId = booking.SpaceId;
        booking.SpaceId = target.Id;
        db.BookingActivities.Add(new BookingActivity
        {
            BookingId = booking.Id,
            Type = BookingActivityType.Moved,
            StaffUserId = staffUserId,
            Note = $"{oldName} → {target.Name}"
        });

        var start = TurkeyTime.ToLocal(booking.StartAt);
        notificationService.Add(booking.UserId, "Your booking was moved",
            $"{oldName} → {target.Name} at {booking.Venue.Name} on {start:dd.MM.yyyy HH:mm}.");
    }

    // A desk reserved for a company takes only that company's bookings; a reserved office takes no rentals
    private async Task<bool> CanMoveToAsync(Booking booking, Guid spaceId)
    {
        if (booking.Space.Type == SpaceType.PrivateOffice)
        {
            // The rental ends at midnight, so its last day is the day before
            var firstDay = DateOnly.FromDateTime(TurkeyTime.ToLocal(booking.StartAt));
            var lastDay = DateOnly.FromDateTime(TurkeyTime.ToLocal(booking.EndAt).AddTicks(-1));
            var today = TurkeyTime.Today;
            return await deskService.IsOfficeFreeAsync(spaceId, firstDay > today ? firstDay : today, lastDay);
        }

        if (booking.Space.Type != SpaceType.Desk)
        {
            return true;
        }

        var day = DateOnly.FromDateTime(TurkeyTime.ToLocal(booking.StartAt));
        var companyId = await deskService.GetReservingCompanyIdAsync(spaceId, day);
        return companyId is null || companyId == booking.CompanyId;
    }
}
