using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Kiosks;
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
    private static readonly TimeSpan EarlyCheckIn = TimeSpan.FromMinutes(15);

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

        return await CheckInAtKioskAsync(userId, kiosk);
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

        EndBreak(open, DateTime.UtcNow);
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

        CheckOut(open, DateTime.UtcNow, false);
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<VenueCheckInsViewModel> GetVenueListAsync(Guid venueId, DateOnly? date)
    {
        var today = TurkeyTime.Today;
        var day = date is null || date > today ? today : date.Value;
        var from = TurkeyTime.ToUtc(day, 0);
        var to = TurkeyTime.ToUtc(day, 24);

        var checkIns = await VenueCheckIns(venueId)
            .Where(c => c.CheckedInAt >= from && c.CheckedInAt < to)
            .OrderByDescending(c => c.CheckedInAt)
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
            Items = checkIns.Select(ToItem).ToList()
        };
    }

    public async Task<ServiceResult> ManualCheckInAsync(Guid venueId, ManualCheckInViewModel model)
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

        var result = await CheckInAtKioskAsync(user.Id, kiosk);
        await kioskScreenService.ShowScanAsync(kiosk, user.Id, CheckInAction.In, result);
        return result;
    }

    public async Task<ServiceResult> StaffCheckOutAsync(Guid venueId, Guid checkInId)
    {
        var checkIn = await db.CheckIns.FirstOrDefaultAsync(c => c.Id == checkInId && c.VenueId == venueId && c.CheckedOutAt == null);
        if (checkIn is null)
        {
            return ServiceResult.Fail("This person is not inside.");
        }

        CheckOut(checkIn, DateTime.UtcNow, false);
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
            var endAt = checkIn.Booking is not null
                ? checkIn.Booking.EndAt
                : await GetClosingTimeAsync(checkIn.VenueId, DateOnly.FromDateTime(TurkeyTime.ToLocal(checkIn.CheckedInAt)));

            if (now >= endAt)
            {
                CheckOut(checkIn, endAt > checkIn.CheckedInAt ? endAt : checkIn.CheckedInAt, true);
            }
        }

        await db.SaveChangesAsync();
    }

    private async Task<ServiceResult> CheckInAtKioskAsync(Guid userId, KioskDevice kiosk)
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
        if (booking is not null)
        {
            return (new CheckIn { VenueId = venueId, UserId = userId, BookingId = booking.Id, CompanyId = booking.CompanyId }, null);
        }

        var today = TurkeyTime.Today;
        var subscription = await db.Subscriptions
            .Where(s => s.VenueId == venueId && s.StartDate <= today && s.EndDate >= today
                && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.GracePeriod)
                && db.CompanyMemberships.Any(m => m.UserId == userId && m.CompanyId == s.CompanyId
                    && m.EndedAt == null && m.Company.ClosedAt == null))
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
        if (hours is null || hours.IsClosed || hours.CloseTime >= new TimeOnly(23, 59))
        {
            return TurkeyTime.ToUtc(day, 24);
        }

        return TurkeyTime.ToUtc(day, hours.CloseTime);
    }

    private static void EndBreak(CheckIn checkIn, DateTime at)
    {
        if (checkIn.BreakStartedAt is null)
        {
            return;
        }

        if (at > checkIn.BreakStartedAt)
        {
            checkIn.TotalBreakMinutes += (int)(at - checkIn.BreakStartedAt.Value).TotalMinutes;
        }

        checkIn.BreakStartedAt = null;
    }

    private static void CheckOut(CheckIn checkIn, DateTime at, bool auto)
    {
        EndBreak(checkIn, at);
        checkIn.CheckedOutAt = at;
        checkIn.AutoCheckedOut = auto;
    }

    private static string GetSource(CheckIn checkIn)
    {
        if (checkIn.Booking is not null)
        {
            var start = TurkeyTime.ToLocal(checkIn.Booking.StartAt);
            var end = TurkeyTime.ToLocal(checkIn.Booking.EndAt);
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
