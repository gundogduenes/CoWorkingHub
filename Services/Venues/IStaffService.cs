using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Venues;

// Venue staff; only managers can change it
public interface IStaffService
{
    Task<StaffIndexViewModel> GetIndexAsync(Guid userId, Guid venueId, bool isManager);

    Task<ServiceResult> AddAsync(Guid userId, Guid venueId, string email);

    Task<ServiceResult> MakeManagerAsync(Guid userId, Guid venueId, Guid staffId);

    Task<ServiceResult> MakeStaffAsync(Guid userId, Guid venueId, Guid staffId);

    Task<ServiceResult> RemoveAsync(Guid userId, Guid venueId, Guid staffId);
}
