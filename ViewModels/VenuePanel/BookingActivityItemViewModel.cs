using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

// One line of the booking timeline, in Turkey time
public class BookingActivityItemViewModel
{
    public DateTime At { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public string? Detail { get; set; }
}
