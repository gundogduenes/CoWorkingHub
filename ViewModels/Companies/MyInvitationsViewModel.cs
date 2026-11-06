namespace CoWorkingHub.ViewModels.Companies;

public class MyInvitationsViewModel
{
    public List<MyInvitationItemViewModel> Items { get; set; } = new();
    public List<MyStaffInvitationItemViewModel> StaffItems { get; set; } = new();
}
