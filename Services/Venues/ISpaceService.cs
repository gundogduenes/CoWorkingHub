using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Venues;

// Spaces of a venue; the manager edits them, all staff can set maintenance
public interface ISpaceService
{
    Task<SpacesIndexViewModel> GetIndexAsync(Guid venueId, bool isManager);

    Task<SpaceFormViewModel> GetNewFormAsync(Guid venueId, Guid? zoneId);

    Task<SpaceFormViewModel?> GetEditFormAsync(Guid venueId, Guid spaceId);

    Task<List<ZoneOptionViewModel>> GetZoneOptionsAsync(Guid venueId);

    Task<List<string>> GetPhotoUrlsAsync(Guid venueId, Guid spaceId);

    Task<ServiceResult> CreateAsync(Guid userId, Guid venueId, SpaceFormViewModel model);

    Task<ServiceResult> UpdateAsync(Guid userId, Guid venueId, Guid spaceId, SpaceFormViewModel model);

    Task<ServiceResult> DeleteAsync(Guid userId, Guid venueId, Guid spaceId);

    Task<ServiceResult> SetMaintenanceAsync(Guid venueId, Guid spaceId, string note);

    Task<ServiceResult> EndMaintenanceAsync(Guid venueId, Guid spaceId);
}
