namespace CoWorkingHub.ViewModels.VenuePanel;

public class StaffIndexViewModel
{
    public bool IsManager { get; set; }
    public int ManagerCount { get; set; }
    public List<StaffMemberViewModel> Members { get; set; } = new();
}
