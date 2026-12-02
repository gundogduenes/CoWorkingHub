using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

// Hours are in the venue's time; EndHour 24 is midnight
public class TodayBookingViewModel
{
    public int StartHour { get; set; }
    public int EndHour { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string SpaceName { get; set; } = string.Empty;
    public SpaceType SpaceType { get; set; }
    public bool IsNow { get; set; }

    // Corporate booking
    public string? CompanyName { get; set; }

    // From the booking's check-in
    public bool IsInside { get; set; }
    public bool IsOnBreak { get; set; }
    public bool IsCheckedOut { get; set; }
}
