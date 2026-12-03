using CoWorkingHub.ViewModels.Companies;
using CoWorkingHub.ViewModels.CompanyPanel;

namespace CoWorkingHub.Services.Companies;

// Companies and their members
public interface ICompanyService
{
    Task<MyCompanyViewModel> GetMineAsync(Guid userId);

    Task<ServiceResult> CreateAsync(Guid userId, CompanyFormViewModel model);

    Task<ServiceResult> LeaveAsync(Guid userId);

    // The company the user manages, or null
    Task<(Guid Id, string Name)?> GetAdminCompanyAsync(Guid userId);

    Task<CompanyDashboardViewModel?> GetDashboardAsync(Guid companyId, Guid? venueId);

    Task<CompanyMembersViewModel> GetMembersAsync(Guid userId, Guid companyId, int page);

    // Company-paid bookings of a month (default: this month)
    Task<CompanySpendingViewModel> GetSpendingAsync(Guid companyId, DateOnly? month);

    Task<ServiceResult> SetLimitAsync(Guid companyId, Guid membershipId, decimal? limit);

    Task<ServiceResult> MakeAdminAsync(Guid companyId, Guid membershipId);

    Task<ServiceResult> MakeEmployeeAsync(Guid companyId, Guid membershipId);

    Task<ServiceResult> RemoveAsync(Guid userId, Guid companyId, Guid membershipId);

    Task<CompanyFormViewModel?> GetSettingsAsync(Guid companyId);

    Task<ServiceResult> UpdateSettingsAsync(Guid companyId, CompanyFormViewModel model);

    // Ends all memberships and pending invitations
    Task<ServiceResult> CloseAsync(Guid companyId);
}
