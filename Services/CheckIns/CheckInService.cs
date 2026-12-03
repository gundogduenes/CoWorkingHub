using CoWorkingHub.Data;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Models;
using CoWorkingHub.Services.Kiosks;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.ViewModels.CheckIns;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.CheckIns;

public class CheckInService(
    AppDbContext db,
    IKioskService kioskService,
    IKioskScreenService kioskScreenService) : ICheckInService
{
    // A booking can be checked in this early
    public static readonly TimeSpan EarlyCheckIn = TimeSpan.FromMinutes(15);

    private const int PageSize = 20;

    public async Task<CheckInPageViewModel> GetPageAsync(Guid userId)
    {
        var model = new CheckInPageViewModel();

        var open = await FindOpenAsync(userId);
        if (open is not null)
        {
            model.State = open.BreakStartedAt is null ? CheckInState.Inside : CheckInState.OnBreak;
            model.CurrentVenueName = open.Venue.Name;
            model.CheckedInAt = TurkeyTime.ToLocal(open.CheckedInAt);
            model.BreakStartedAt = open.BreakStartedAt is null ? null : TurkeyTime.ToLocal(open.BreakStartedAt.Value);
            model.TotalBreakMinutes = open.TotalBreakMinutes;
            model.Source = GetSource(open);
        }

        return model;
    }

    public async Task<ServiceResult> CheckInAsync(Guid userId, Guid kioskId)
    {
        var kiosk = await FindActiveKioskAsync(kioskId);
        if (kiosk is null)
        {
            return ServiceResult.Fail("Please scan the QR code again.");
        }

        return await CheckInAtKioskAsync(userId, kiosk, null);
    }

    public async Task<ServiceResult> BreakAsync(Guid userId, Guid kioskId)
    {
        var (open, error) = await FindOpenAtKioskAsync(userId, kioskId);
        if (open is null)
        {
            return ServiceResult.Fail(error!);
        }

        if (open.BreakStartedAt is not null)
        {
            return ServiceResult.Fail("You are already on a break.");
        }

        open.BreakStartedAt = DateTime.UtcNow;
        AddActivity(open, BookingActivityType.BreakStarted, kioskId, null, null, open.BreakStartedAt.Value);
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> BackAsync(Guid userId, Guid kioskId)
    {
        var (open, error) = await FindOpenAtKioskAsync(userId, kioskId);
        if (open is null)
        {
            return ServiceResult.Fail(error!);
        }

        if (open.BreakStartedAt is null)
        {
            return ServiceResult.Fail("You are not on a break.");
        }

        EndBreak(open, DateTime.UtcNow, kioskId, null);
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> CheckOutAsync(Guid userId, Guid kioskId)
    {
        var (open, error) = await FindOpenAtKioskAsync(userId, kioskId);
        if (open is null)
        {
            return ServiceResult.Fail(error!);
        }

        if (open.BreakStartedAt is not null)
        {
            return ServiceResult.Fail("You are on a break. Please come back inside first.");
        }

        CheckOut(open, DateTime.UtcNow, false, kioskId, null);
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<VenueCheckInsViewModel> GetVenueListAsync(Guid venueId, DateOnly? date, int page)
    {
        var today = TurkeyTime.Today;
        var day = date is null || date > today ? today : date.Value;
        var (from, to) = TurkeyTime.DayRange(day);

        var dayCheckIns = VenueCheckIns(venueId).Where(c => c.CheckedInAt >= from && c.CheckedInAt < to);
        var totalCount = await dayCheckIns.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var checkIns = await dayCheckIns
            .OrderByDescending(c => c.CheckedInAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        var inside = day == today
            ? await VenueCheckIns(venueId).Where(c => c.CheckedOutAt == null).OrderBy(c => c.CheckedInAt).ToListAsync()
            : new List<CheckIn>();

        return new VenueCheckInsViewModel
        {
            Date = day,
            PreviousDate = day.AddDays(-1),
            NextDate = day < today ? day.AddDays(1) : null,
            InsideCount = inside.Count(c => c.BreakStartedAt == null),
            OnBreakCount = inside.Count(c => c.BreakStartedAt != null),
            Inside = inside.Select(ToItem).ToList(),
            Items = checkIns.Select(ToItem).ToList(),
            TotalCount = totalCount,
            Page = page,
            TotalPages = totalPages
        };
    }

    public async Task<ServiceResult> ManualCheckInAsync(Guid venueId, Guid staffUserId, ManualCheckInViewModel model)
    {
        var kiosk = await kioskService.FindByManualCodeAsync(model.Code, venueId);
        if (kiosk is null)
        {
            return ServiceResult.Fail("The code is wrong or has changed. Please enter the code on the kiosk screen.");
        }

        var email = model.Email.Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email && u.DeletedAt == null);
        if (user is null)
        {
            return ServiceResult.Fail("No customer has this email.");
        }

        var result = await CheckInAtKioskAsync(user.Id, kiosk, staffUserId);
        await kioskScreenService.ShowScanAsync(kiosk, user.Id, CheckInAction.In, result);
        return result;
    }

    public async Task<ServiceResult> StaffCheckOutAsync(Guid venueId, Guid staffUserId, Guid checkInId)
    {
        var checkIn = await db.CheckIns.FirstOrDefaultAsync(c => c.Id == checkInId && c.VenueId == venueId && c.CheckedOutAt == null);
        if (checkIn is null)
        {
            return ServiceResult.Fail("This person is not inside.");
        }

        CheckOut(checkIn, DateTime.UtcNow, false, null, staffUserId);
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public Task<int> GetInsideCountAsync(Guid venueId)
    {
        return db.CheckIns.CountAsync(c => c.VenueId == venueId && c.CheckedOutAt == null);
    }

    public async Task AutoCheckOutAsync()
    {
        var now = DateTime.UtcNow;
        var checkIns = await db.CheckIns
            .Include(c => c.Booking)
            .Where(c => c.CheckedOutAt == null)
            .ToListAsync();

        foreach (var checkIn in checkIns)
        {
            // An office rental lasts months, so its day ends when the venue closes
            var endAt = checkIn.Booking is not null && checkIn.Booking.RentalMonths is null
                ? checkIn.Booking.EndAt
                : await GetClosingTimeAsync(checkIn.VenueId, DateOnly.FromDateTime(TurkeyTime.ToLocal(checkIn.CheckedInAt)));

            if (now >= endAt)
            {
                CheckOut(checkIn, endAt > checkIn.CheckedInAt ? endAt : checkIn.CheckedInAt, true, null, null);
            }
        }

        await db.SaveChangesAsync();
    }

    private async Task<ServiceResult> CheckInAtKioskAsync(Guid userId, KioskDevice kiosk, Guid? staffUserId)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();

        // One check-in at a time for the user
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM \"Users\" WHERE \"Id\" = {userId} FOR UPDATE");

        var open = await FindOpenAsync(userId);
        if (open is not null)
        {
            return ServiceResult.Fail($"You are already checked in at {open.Venue.Name}.");
        }

        var (reason, error) = await FindReasonAsync(userId, kiosk.VenueId);
        if (reason is null)
        {
            return ServiceResult.Fail(error!);
        }

        reason.KioskDeviceId = kiosk.Id;
        db.CheckIns.Add(reason);
        AddActivity(reason, BookingActivityType.CheckedIn, kiosk.Id, staffUserId, null, reason.CheckedInAt);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult.Success();
    }

    // A new check-in based on a booking or the company's subscription, or the reason why not
    private async Task<(CheckIn? CheckIn, string? Error)> FindReasonAsync(Guid userId, Guid venueId)
    {
        var now = DateTime.UtcNow;
        var booking = await db.Bookings
            .Where(b => b.UserId == userId && b.VenueId == venueId && b.Status == BookingStatus.Confirmed
                && b.StartAt <= now + EarlyCheckIn && b.EndAt > now)
            .OrderBy(b => b.StartAt)
            .FirstOrDefaultAsync();
        var today = TurkeyTime.Today;
        if (booking is not null && booking.RentalMonths is not null)
        {
            // A rented office can be used every day while the venue is open
            var opensAt = await GetOpeningTimeAsync(venueId, today);
            var closesAt = await GetClosingTimeAsync(venueId, today);
            if (opensAt is null || now < opensAt || now >= closesAt)
            {
                return (null, "The venue is closed now.");
            }
        }

        if (booking is not null)
        {
            return (new CheckIn { VenueId = venueId, UserId = userId, BookingId = booking.Id, CompanyId = booking.CompanyId }, null);
        }

        // Companies the user is an active member of (runs as a subquery)
        var companyIds = db.CompanyMemberships.ActiveMembership().Where(m => m.UserId == userId).Select(m => m.CompanyId);
        var subscription = await db.Subscriptions
            .Where(s => s.VenueId == venueId && s.StartDate <= today && s.EndDate >= today
                && SubscriptionStatuses.Running.Contains(s.Status)
                && companyIds.Contains(s.CompanyId))
            .FirstOrDefaultAsync();
        if (subscription is null)
        {
            return (null, "You have no booking here right now.");
        }

        var openAt = await GetOpeningTimeAsync(venueId, today);
        var closeAt = await GetClosingTimeAsync(venueId, today);
        if (openAt is null || now < openAt || now >= closeAt)
        {
            return (null, "The venue is closed now.");
        }

        return (new CheckIn { VenueId = venueId, UserId = userId, SubscriptionId = subscription.Id, CompanyId = subscription.CompanyId }, null);
    }

    private async Task<(CheckIn? CheckIn, string? Error)> FindOpenAtKioskAsync(Guid userId, Guid kioskId)
    {
        var kiosk = await FindActiveKioskAsync(kioskId);
        if (kiosk is null)
        {
            return (null, "Please scan the QR code again.");
        }

        var open = await FindOpenAsync(userId);
        if (open is null)
        {
            return (null, "You are not checked in.");
        }

        if (open.VenueId != kiosk.VenueId)
        {
            return (null, $"You are checked in at {open.Venue.Name}. Please use a kiosk there.");
        }

        return (open, null);
    }

    private Task<CheckIn?> FindOpenAsync(Guid userId)
    {
        return db.CheckIns
            .Include(c => c.Venue)
            .Include(c => c.Booking).ThenInclude(b => b!.Space)
            .Include(c => c.Company)
            .FirstOrDefaultAsync(c => c.UserId == userId && c.CheckedOutAt == null);
    }

    private Task<KioskDevice?> FindActiveKioskAsync(Guid kioskId)
    {
        return db.KioskDevices
            .Include(k => k.Venue)
            .FirstOrDefaultAsync(k => k.Id == kioskId && k.Status == KioskStatus.Active);
    }

    private IQueryable<CheckIn> VenueCheckIns(Guid venueId)
    {
        return db.CheckIns
            .AsNoTracking()
            .Include(c => c.User)
            .Include(c => c.Booking).ThenInclude(b => b!.Space)
            .Include(c => c.Company)
            .Where(c => c.VenueId == venueId);
    }

    private async Task<DateTime?> GetOpeningTimeAsync(Guid venueId, DateOnly day)
    {
        var hours = await db.WorkingHours.FirstOrDefaultAsync(h => h.VenueId == venueId && h.DayOfWeek == day.DayOfWeek);
        if (hours is null || hours.IsClosed)
        {
            return null;
        }

        return TurkeyTime.ToUtc(day, hours.OpenTime);
    }

    // When the venue closes that day; the end of the day if it is open 24 hours or closed
    private async Task<DateTime> GetClosingTimeAsync(Guid venueId, DateOnly day)
    {
        var hours = await db.WorkingHours.FirstOrDefaultAsync(h => h.VenueId == venueId && h.DayOfWeek == day.DayOfWeek);
        if (hours is null || hours.IsClosed || hours.CloseTime == WorkingHourTime.Midnight)
        {
            return TurkeyTime.ToUtc(day, 24);
        }

        return TurkeyTime.ToUtc(day, hours.CloseTime);
    }

    private void EndBreak(CheckIn checkIn, DateTime at, Guid? kioskId, Guid? staffUserId)
    {
        if (checkIn.BreakStartedAt is null)
        {
            return;
        }

        var minutes = 0;
        if (at > checkIn.BreakStartedAt)
        {
            minutes = (int)(at - checkIn.BreakStartedAt.Value).TotalMinutes;
            checkIn.TotalBreakMinutes += minutes;
        }

        checkIn.BreakStartedAt = null;
        AddActivity(checkIn, BookingActivityType.BreakEnded, kioskId, staffUserId, $"{minutes} min", at);
    }

    private void CheckOut(CheckIn checkIn, DateTime at, bool auto, Guid? kioskId, Guid? staffUserId)
    {
        EndBreak(checkIn, at, kioskId, staffUserId);
        checkIn.CheckedOutAt = at;
        checkIn.AutoCheckedOut = auto;
        AddActivity(checkIn, auto ? BookingActivityType.AutoCheckedOut : BookingActivityType.CheckedOut, kioskId, staffUserId, null, at);
    }

    // Only check-ins of a booking get a timeline; subscription check-ins don't
    private void AddActivity(CheckIn checkIn, BookingActivityType type, Guid? kioskId, Guid? staffUserId, string? note, DateTime at)
    {
        if (checkIn.BookingId is null)
        {
            return;
        }

        db.BookingActivities.Add(new BookingActivity
        {
            BookingId = checkIn.BookingId.Value,
            Type = type,
            KioskDeviceId = kioskId,
            StaffUserId = staffUserId,
            Note = note,
            CreatedAt = at
        });
    }

    private static string GetSource(CheckIn checkIn)
    {
        if (checkIn.Booking is not null)
        {
            var start = TurkeyTime.ToLocal(checkIn.Booking.StartAt);
            var end = TurkeyTime.ToLocal(checkIn.Booking.EndAt);
            if (checkIn.Booking.RentalMonths is not null)
            {
                return $"{checkIn.Booking.Space.Name} · rented until {end.AddDays(-1):d MMM}";
            }

            return $"{checkIn.Booking.Space.Name} · {start:HH:mm}-{end:HH:mm}";
        }

        return $"{checkIn.Company?.Name} subscription";
    }

    private static CheckInItemViewModel ToItem(CheckIn checkIn)
    {
        return new CheckInItemViewModel
        {
            Id = checkIn.Id,
            FullName = checkIn.User.FirstName + " " + checkIn.User.LastName,
            Email = checkIn.User.Email,
            Source = GetSource(checkIn),
            CheckedInAt = TurkeyTime.ToLocal(checkIn.CheckedInAt),
            CheckedOutAt = checkIn.CheckedOutAt is null ? null : TurkeyTime.ToLocal(checkIn.CheckedOutAt.Value),
            BreakStartedAt = checkIn.BreakStartedAt is null ? null : TurkeyTime.ToLocal(checkIn.BreakStartedAt.Value),
            TotalBreakMinutes = checkIn.TotalBreakMinutes,
            AutoCheckedOut = checkIn.AutoCheckedOut,
            IsInside = checkIn.IsInside,
            IsOnBreak = checkIn.IsOnBreak
        };
    }
}
