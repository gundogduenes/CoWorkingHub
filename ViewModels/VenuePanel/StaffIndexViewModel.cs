namespace CoWorkingHub.ViewModels.VenuePanel;

public class StaffIndexViewModel
{
    public bool IsManager { get; set; }
    public int ManagerCount { get; set; }
    public List<StaffMemberViewModel> Members { get; set; } = new();

    // Pending invitations, only for managers
    public List<StaffInvitationItemViewModel> Invitations { get; set; } = new();
}
