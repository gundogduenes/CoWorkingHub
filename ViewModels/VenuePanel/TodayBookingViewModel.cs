namespace CoWorkingHub.ViewModels.VenuePanel;

// Hours are in the venue's time; EndHour 24 is midnight
public class TodayBookingViewModel
{
    public int StartHour { get; set; }
    public int EndHour { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string SpaceName { get; set; } = string.Empty;
    public bool IsNow { get; set; }
}
