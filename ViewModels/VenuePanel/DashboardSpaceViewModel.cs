using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class DashboardSpaceViewModel
{
    public string Name { get; set; } = string.Empty;
    public SpaceType Type { get; set; }

    // A booking covers this moment
    public bool IsBusy { get; set; }
    public bool IsMaintenance { get; set; }
    public string? StatusNote { get; set; }

    // The booking happening now, in Turkey time
    public string? BookingCustomerName { get; set; }
    public DateTime? BookingStartAt { get; set; }
    public DateTime? BookingEndAt { get; set; }
}
