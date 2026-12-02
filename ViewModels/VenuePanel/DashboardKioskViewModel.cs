namespace CoWorkingHub.ViewModels.VenuePanel;

public class DashboardKioskViewModel
{
    public string Name { get; set; } = string.Empty;
    public bool IsOnline { get; set; }

    // UTC
    public DateTime? LastSeenAt { get; set; }
}
