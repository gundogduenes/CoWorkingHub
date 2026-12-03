using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.Admin;

namespace CoWorkingHub.Services.VenueApplications;

// Admin side of venue applications.
public interface IVenueApplicationReviewService
{
    // For the badge in the admin menu
    Task<int> CountPendingAsync();

    // null = all
    Task<ApplicationIndexViewModel> GetListAsync(ApplicationStatus? status, int page);

    Task<ApplicationDetailsViewModel?> GetDetailsAsync(Guid applicationId);

    // Creates the venue and makes the applicant its manager.
    Task<ServiceResult> ApproveAsync(Guid applicationId, Guid adminId);

    Task<ServiceResult> RequestRevisionAsync(Guid applicationId, Guid adminId, string note);

    Task<ServiceResult> RejectAsync(Guid applicationId, Guid adminId, string note);
}
