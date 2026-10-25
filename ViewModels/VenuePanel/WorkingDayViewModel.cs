using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.VenuePanel;

// One day of the week; times are whole hours
public class WorkingDayViewModel
{
    public DayOfWeek Day { get; set; }

    public bool IsClosed { get; set; }

    public bool IsOpen24Hours { get; set; }

    [Range(0, 23, ErrorMessage = "Opening time must be between 00:00 and 23:00.")]
    public int OpenHour { get; set; } = 9;

    // 24 = midnight
    [Range(1, 24, ErrorMessage = "Closing time must be between 01:00 and 24:00.")]
    public int CloseHour { get; set; } = 18;
}
