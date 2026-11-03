using CoWorkingHub.Models;
using CoWorkingHub.ViewModels.CompanyPanel;
using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Subscriptions;

// Desks reserved for company subscriptions
public interface IDeskAllocationService
{
    // Zones that have at least deskCount free desks for the dates
    Task<List<DeskZoneOptionViewModel>> GetZoneOptionsAsync(Guid venueId, DateOnly startDate, DateOnly endDate, int deskCount);

    // Free desks of a zone in order; empty if there are not enough
    Task<List<Space>> PickDesksAsync(Guid venueId, Guid zoneId, DateOnly startDate, DateOnly endDate, int deskCount);

    // Desks for a new period of the subscription: its current desks first, then the same zone; empty if not enough
    Task<List<Space>> PickKeepingDesksAsync(Guid venueId, Guid subscriptionId, DateOnly startDate, DateOnly endDate, int deskCount);

    // Locks the venue's desks until the transaction ends
    Task LockDesksAsync(Guid venueId);

    // Company the desk is reserved for on that day, or null
    Task<Guid?> GetReservingCompanyIdAsync(Guid spaceId, DateOnly day);

    // True if the desk is reserved today or later
    Task<bool> HasReservationAsync(Guid spaceId);

    // Null if the allocation can't be changed
    Task<List<SpaceOptionViewModel>?> GetChangeOptionsAsync(Guid venueId, Guid allocationId);

    Task<ServiceResult> ChangeDeskAsync(Guid userId, Guid venueId, ChangeDeskViewModel model);
}
