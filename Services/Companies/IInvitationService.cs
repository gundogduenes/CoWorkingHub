using CoWorkingHub.ViewModels.Companies;
using CoWorkingHub.ViewModels.CompanyPanel;

namespace CoWorkingHub.Services.Companies;

// Company invitations; they go to registered users by email
public interface IInvitationService
{
    Task<CompanyInvitationsViewModel> GetForCompanyAsync(Guid companyId);

    Task<ServiceResult> InviteAsync(Guid userId, Guid companyId, InviteMemberViewModel model);

    Task<ServiceResult> CancelAsync(Guid companyId, Guid invitationId);

    Task<MyInvitationsViewModel> GetMineAsync(Guid userId);

    Task<ServiceResult> AcceptAsync(Guid userId, Guid invitationId);

    Task<ServiceResult> RejectAsync(Guid userId, Guid invitationId);
}
