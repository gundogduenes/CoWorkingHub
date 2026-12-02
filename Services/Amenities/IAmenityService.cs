using CoWorkingHub.Models;
using CoWorkingHub.ViewModels.Admin;
using CoWorkingHub.ViewModels.Catalog;

namespace CoWorkingHub.Services.Amenities;

public interface IAmenityService
{
    // Active amenities by name, for the pickers and the search filter
    Task<List<AmenityViewModel>> GetActiveAsync();

    // Chosen ids as amenities; null when one of them is not an active amenity
    Task<List<Amenity>?> GetChosenAsync(List<Guid> ids);

    // Admin amenities page
    Task<AmenitiesIndexViewModel> GetIndexAsync();
    Task<AmenityFormViewModel?> GetEditFormAsync(Guid id);
    Task<ServiceResult> CreateAsync(AmenityFormViewModel model);
    Task<ServiceResult> UpdateAsync(Guid id, AmenityFormViewModel model);

    // An inactive amenity is hidden on the site and cannot be chosen
    Task<ServiceResult> SetActiveAsync(Guid id, bool isActive);
}
