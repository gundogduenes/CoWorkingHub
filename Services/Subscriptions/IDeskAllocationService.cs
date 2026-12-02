using CoWorkingHub.Models;
using CoWorkingHub.ViewModels.CompanyPanel;
using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Subscriptions;

// Desks and private offices reserved for company subscriptions
public interface IDeskAllocationService
{
    // Zones that have at least deskCount free desks for the dates
    Task<List<DeskZoneOptionViewModel>> GetZoneOptionsAsync(Guid venueId, DateOnly startDate, DateOnly endDate, int deskCount);

    // Free desks of a zone in order; empty if there are not enough
    Task<List<Space>> PickDesksAsync(Guid venueId, Guid zoneId, DateOnly startDate, DateOnly endDate, int deskCount);

    // Desks for a new period of the subscription: its current desks first, then the same zone; empty if not enough
    Task<List<Space>> PickKeepingDesksAsync(Guid venueId, Guid subscriptionId, DateOnly startDate, DateOnly endDate, int deskCount);

    // Private offices free for the whole period; the kept subscription's own offices count as free
    Task<List<SpaceOptionViewModel>> GetFreeOfficesAsync(Guid venueId, Guid? keepSubscriptionId, DateOnly startDate, DateOnly endDate);

    // The chosen offices if all of them are free and there are exactly officeCount; empty otherwise
    Task<List<Space>> PickChosenOfficesAsync(Guid venueId, Guid? keepSubscriptionId, DateOnly startDate, DateOnly endDate,
        List<Guid> officeIds, int officeCount);

    // Offices the subscription holds, latest first
    Task<List<Guid>> GetCurrentOfficeIdsAsync(Guid subscriptionId);

    // Private offices for a period: the kept subscription's current offices first; empty if not enough
    Task<List<Space>> PickOfficesAsync(Guid venueId, Guid? keepSubscriptionId, DateOnly startDate, DateOnly endDate, int officeCount);

    // True if the office has no reservation and no booking between the dates
    Task<bool> IsOfficeFreeAsync(Guid spaceId, DateOnly startDate, DateOnly endDate);

    // Locks the venue's desks and private offices until the transaction ends
    Task LockSpacesAsync(Guid venueId);

    // Company the desk is reserved for on that day, or null
    Task<Guid?> GetReservingCompanyIdAsync(Guid spaceId, DateOnly day);

    // Reserved desks of the list on that day, as desk id -> company id
    Task<Dictionary<Guid, Guid>> GetReservingCompaniesAsync(List<Guid> spaceIds, DateOnly day);

    // True if the desk is reserved today or later
    Task<bool> HasReservationAsync(Guid spaceId);

    // Null if the allocation can't be changed
    Task<List<SpaceOptionViewModel>?> GetChangeOptionsAsync(Guid venueId, Guid allocationId);

    Task<ServiceResult> ChangeDeskAsync(Guid userId, Guid venueId, ChangeDeskViewModel model);
}
