using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.VenueApplications;

namespace CoWorkingHub.Services.VenueApplications;

// Applicant side of venue applications.
public interface IVenueApplicationService
{
    // Null if the user can start a new application, otherwise the reason.
    Task<string?> GetApplyBlockedReasonAsync(Guid userId);

    // null = all
    Task<VenueApplicationIndexViewModel> GetMineAsync(Guid userId, ApplicationStatus? status);

    Task<VenueApplicationFormViewModel?> GetForEditAsync(Guid userId, Guid applicationId);

    Task<ServiceResult> CreateAsync(Guid userId, VenueApplicationFormViewModel model);

    Task<ServiceResult> UpdateAsync(Guid userId, Guid applicationId, VenueApplicationFormViewModel model);
}
