using CoWorkingHub.Data;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Models;
using CoWorkingHub.Services.Subscriptions;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Catalog;

public class SpaceAvailabilityService(AppDbContext db) : ISpaceAvailabilityService
{
    public async Task<HashSet<Guid>> GetAvailableSpaceIdsAsync(List<Guid> venueIds, DateOnly day, Guid? companyId, Guid? userId)
    {
        var data = await LoadAsync(venueIds, day, day, userId);

        var available = new HashSet<Guid>();
        foreach (var space in data.Spaces)
        {
            if (IsFree(space, day, companyId, data.WorkingHours, data.Bookings, data.Reservations, data.OwnBookings))
            {
                available.Add(space.Id);
            }
        }

        return available;
    }

    public async Task<HashSet<DateOnly>> GetFullDaysAsync(Guid venueId, DateOnly from, DateOnly to, Guid? companyId, Guid? userId)
    {
        var data = await LoadAsync(new List<Guid> { venueId }, from, to, userId);

        // Only company members can rent offices, so for others offices don't make a day free
        if (companyId is null)
        {
            data.Spaces = data.Spaces.Where(s => s.Type != SpaceType.PrivateOffice).ToList();
        }

        var fullDays = new HashSet<DateOnly>();
        for (var day = from; day <= to; day = day.AddDays(1))
        {
            if (!data.Spaces.Any(s => IsFree(s, day, companyId, data.WorkingHours, data.Bookings, data.Reservations, data.OwnBookings)))
            {
                fullDays.Add(day);
            }
        }

        return fullDays;
    }

    // Spaces, opening hours, bookings and package reservations of the venues for the days,
    // and the user's own bookings at any venue
    private async Task<(List<Space> Spaces, List<WorkingHour> WorkingHours, List<Booking> Bookings, List<DeskAllocation> Reservations, List<Booking> OwnBookings)> LoadAsync(
        List<Guid> venueIds, DateOnly from, DateOnly to, Guid? userId)
    {
        var (rangeStart, rangeEnd) = TurkeyTime.DayRange(from, to);

        var spaces = await db.Spaces
            .Where(s => venueIds.Contains(s.VenueId) && !s.IsDeleted && s.Status == SpaceStatus.Active)
            .AsNoTracking()
            .ToListAsync();

        var workingHours = await db.WorkingHours
            .Where(w => venueIds.Contains(w.VenueId))
            .ToListAsync();

        var bookings = await db.Bookings
            .Where(b => venueIds.Contains(b.VenueId) && b.Status != BookingStatus.Cancelled
                && b.StartAt < rangeEnd && b.EndAt > rangeStart)
            .AsNoTracking()
            .ToListAsync();

        // Desks and offices held by company packages
        var reservations = await db.DeskAllocations
            .Where(a => venueIds.Contains(a.Space.VenueId) && a.StartDate <= to && a.EndDate >= from
                && SubscriptionStatuses.Holding.Contains(a.Subscription.Status))
            .Include(a => a.Subscription)
            .AsNoTracking()
            .ToListAsync();

        var ownBookings = new List<Booking>();
        if (userId is not null)
        {
            ownBookings = await db.Bookings
                .Where(b => b.UserId == userId && b.Status != BookingStatus.Cancelled
                    && b.StartAt < rangeEnd && b.EndAt > rangeStart)
                .Include(b => b.Space)
                .AsNoTracking()
                .ToListAsync();
        }

        return (spaces, workingHours, bookings, reservations, ownBookings);
    }

    private static bool IsFree(Space space, DateOnly day, Guid? companyId, List<WorkingHour> workingHours,
        List<Booking> bookings, List<DeskAllocation> reservations, List<Booking> ownBookings)
    {
        var (dayStart, dayEnd) = TurkeyTime.DayRange(day);
        var spaceBookings = bookings.Where(b => b.SpaceId == space.Id && b.StartAt < dayEnd && b.EndAt > dayStart).ToList();
        // The user can't book two spaces of the same type at once, like on the booking page
        var userBookings = ownBookings.Where(b => b.Space.Type == space.Type && b.StartAt < dayEnd && b.EndAt > dayStart).ToList();
        var reservation = reservations.FirstOrDefault(r => r.SpaceId == space.Id && r.StartDate <= day && r.EndDate >= day);

        // An office is rented for whole days
        if (space.Type == SpaceType.PrivateOffice)
        {
            return reservation is null && spaceBookings.Count == 0;
        }

        if (reservation is not null && reservation.Subscription.CompanyId != companyId)
        {
            return false;
        }

        var hours = workingHours.FirstOrDefault(w => w.VenueId == space.VenueId && w.DayOfWeek == day.DayOfWeek);
        if (hours is null || hours.IsClosed)
        {
            return false;
        }

        // Same hour blocks as the booking page: whole hours that have not started yet.
        // The space is free when enough hours in a row are free for the shortest booking.
        var now = DateTime.UtcNow;
        var close = WorkingHourTime.ToHour(hours.CloseTime);
        var freeInRow = 0;
        for (var hour = hours.OpenTime.Hour; hour < close; hour++)
        {
            var start = TurkeyTime.ToUtc(day, hour);
            var end = start.AddHours(1);
            if (start > now && !spaceBookings.Any(b => b.StartAt < end && b.EndAt > start)
                && !userBookings.Any(b => b.StartAt < end && b.EndAt > start))
            {
                freeInRow++;
                if (freeInRow >= space.MinBookingHours)
                {
                    return true;
                }
            }
            else
            {
                freeInRow = 0;
            }
        }

        return false;
    }
}
