namespace CoWorkingHub.ViewModels.CompanyPanel;

public class CompanyInvitationsViewModel
{
    public List<CompanyInvitationViewModel> Items { get; set; } = new();
    public InviteMemberViewModel Form { get; set; } = new();
}
