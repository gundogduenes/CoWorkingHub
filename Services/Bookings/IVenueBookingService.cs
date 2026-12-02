using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Bookings;

// Bookings of a venue, for the venue panel
public interface IVenueBookingService
{
    Task<VenueBookingsViewModel> GetListAsync(Guid venueId, bool isManager, string? tab, DateOnly? date, string? query, int page);

    // Free active spaces of the same type for the booking's time; null if it can't be moved
    Task<List<SpaceOptionViewModel>?> GetTransferOptionsAsync(Guid venueId, Guid bookingId);

    Task<ServiceResult> TransferAsync(Guid venueId, Guid staffUserId, Guid bookingId, Guid targetSpaceId);

    // Moves the upcoming and ongoing bookings of a space that will be deleted to free spaces of the same type.
    // Fails if one of them has no free space; the caller locks the spaces and saves
    Task<ServiceResult> MoveAllAsync(Guid spaceId, Guid staffUserId);

    // The booking with its timeline (check-ins, breaks, moves); null if not found
    Task<VenueBookingDetailsViewModel?> GetDetailsAsync(Guid venueId, Guid bookingId);

    // Fills the stats and the 30-day chart of the dashboard
    Task AddDashboardStatsAsync(VenueDashboardViewModel model, Guid venueId);
}
