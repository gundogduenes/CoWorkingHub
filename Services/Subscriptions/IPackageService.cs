using CoWorkingHub.ViewModels.Catalog;
using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Subscriptions;

// Company packages of a venue
public interface IPackageService
{
    Task<PackagesIndexViewModel> GetIndexAsync(Guid venueId);

    Task<PackageFormViewModel> GetNewFormAsync(Guid venueId);

    Task<PackageFormViewModel?> GetEditFormAsync(Guid venueId, Guid packageId);

    Task<int> GetMaxDeskCountAsync(Guid venueId);

    // Private offices of the venue, the limit of a package
    Task<int> GetOfficeCountAsync(Guid venueId);

    Task<ServiceResult> CreateAsync(Guid userId, Guid venueId, PackageFormViewModel model);

    Task<ServiceResult> UpdateAsync(Guid userId, Guid venueId, Guid packageId, PackageFormViewModel model);

    Task<ServiceResult> SetActiveAsync(Guid userId, Guid venueId, Guid packageId, bool isActive);

    // Active packages for the venue page, cheapest first
    Task<List<CatalogPackageViewModel>> GetActiveAsync(Guid venueId);
}
