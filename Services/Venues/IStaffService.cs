using CoWorkingHub.ViewModels.Companies;
using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Venues;

// Venue staff and staff invitations; only managers can change the staff
public interface IStaffService
{
    Task<StaffIndexViewModel> GetIndexAsync(Guid userId, Guid venueId, bool isManager);

    // The email may not have an account yet
    Task<ServiceResult> InviteAsync(Guid userId, Guid venueId, string email);

    Task<ServiceResult> CancelInvitationAsync(Guid userId, Guid venueId, Guid invitationId);

    Task<ServiceResult> MakeManagerAsync(Guid userId, Guid venueId, Guid staffId);

    Task<ServiceResult> MakeStaffAsync(Guid userId, Guid venueId, Guid staffId);

    Task<ServiceResult> RemoveAsync(Guid userId, Guid venueId, Guid staffId);

    // Invitations sent to the signed-in user's email
    Task<List<MyStaffInvitationItemViewModel>> GetMyInvitationsAsync(Guid userId);

    Task<ServiceResult> AcceptInvitationAsync(Guid userId, Guid invitationId);

    Task<ServiceResult> RejectInvitationAsync(Guid userId, Guid invitationId);
}
