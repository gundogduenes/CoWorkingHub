using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.Admin;

namespace CoWorkingHub.Services.Venues;

// Admin: venue list, suspension and manager assignment
public interface IVenueAdminService
{
    Task<AdminVenueIndexViewModel> GetListAsync(VenueStatus? status, string? query, int page);

    Task<AdminVenueDetailsViewModel?> GetDetailsAsync(Guid venueId);

    Task<ServiceResult> SuspendAsync(Guid venueId, string reason);

    Task<ServiceResult> UnsuspendAsync(Guid venueId);

    Task<ServiceResult> MakeManagerAsync(Guid venueId, Guid staffId);
}
