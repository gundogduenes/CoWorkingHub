using CoWorkingHub.ViewModels.Admin;

namespace CoWorkingHub.Services.Companies;

// Admin panel: company list and details (view only)
public interface ICompanyAdminService
{
    Task<AdminCompanyIndexViewModel> GetListAsync(string? status, string? query, int page);

    Task<AdminCompanyDetailsViewModel?> GetDetailsAsync(Guid companyId);
}
