namespace CoWorkingHub.Services.Catalog;

// Which spaces can still be booked or rented on a day
public interface ISpaceAvailabilityService
{
    // Active spaces of the venues that are free on the day: desks and meeting rooms with at least one free hour
    // while the venue is open, private offices with no rental or package for the day.
    // A desk reserved for the given company counts as free for it.
    // Hours the user already has a booking of the same space type are not free for them.
    Task<HashSet<Guid>> GetAvailableSpaceIdsAsync(List<Guid> venueIds, DateOnly day, Guid? companyId, Guid? userId);

    // Days in the range when no space of the venue is free; offices only count for company members
    Task<HashSet<DateOnly>> GetFullDaysAsync(Guid venueId, DateOnly from, DateOnly to, Guid? companyId, Guid? userId);
}
