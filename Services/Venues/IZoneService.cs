namespace CoWorkingHub.Services.Venues;

// Zones (floors or areas) of a venue; only the manager can change them
public interface IZoneService
{
    Task<ServiceResult> CreateAsync(Guid userId, Guid venueId, string name);

    Task<ServiceResult> RenameAsync(Guid userId, Guid venueId, Guid zoneId, string name);

    Task<ServiceResult> DeleteAsync(Guid userId, Guid venueId, Guid zoneId);

    // ids = the venue's zones in the new order
    Task<ServiceResult> ReorderAsync(Guid userId, Guid venueId, List<Guid> ids);
}
