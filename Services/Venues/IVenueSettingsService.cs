using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Venues;

// Venue panel settings; only the manager can change them
public interface IVenueSettingsService
{
    Task<VenueDashboardViewModel?> GetDashboardAsync(Guid venueId);

    Task<VenueDetailsViewModel?> GetDetailsAsync(Guid venueId);

    Task<ServiceResult> UpdateDetailsAsync(Guid userId, Guid venueId, VenueDetailsViewModel model);

    Task<WorkingHoursViewModel> GetWorkingHoursAsync(Guid venueId);

    Task<ServiceResult> UpdateWorkingHoursAsync(Guid userId, Guid venueId, WorkingHoursViewModel model);

    Task<CancellationPolicyViewModel?> GetCancellationPolicyAsync(Guid venueId);

    Task<ServiceResult> UpdateCancellationPolicyAsync(Guid userId, Guid venueId, CancellationPolicyViewModel model);

    Task<ServiceResult> GoLiveAsync(Guid userId, Guid venueId);

    Task<ServiceResult> TakeOfflineAsync(Guid userId, Guid venueId);

    // Returns true if a live venue was taken offline
    Task<bool> TakeOfflineIfIncompleteAsync(Guid venueId);
}
