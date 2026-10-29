using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Bookings;

// Bookings of a venue, for the venue panel
public interface IVenueBookingService
{
    Task<VenueBookingsViewModel> GetListAsync(Guid venueId, bool isManager, string? tab, DateOnly? date, Guid? spaceId, int page);

    // Free active spaces of the same type for the booking's time; null if it can't be moved
    Task<List<SpaceOptionViewModel>?> GetTransferOptionsAsync(Guid venueId, Guid bookingId);

    Task<ServiceResult> TransferAsync(Guid venueId, Guid bookingId, Guid targetSpaceId);

    // Fills the stats and the 30-day chart of the dashboard
    Task AddDashboardStatsAsync(VenueDashboardViewModel model, Guid venueId);
}
