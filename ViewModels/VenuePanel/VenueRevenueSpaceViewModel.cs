using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

// A space, or a desk pool shown as "Desk 101 - 120"
public class VenueRevenueSpaceViewModel
{
    public string Name { get; set; } = string.Empty;
    public string? ZoneName { get; set; }
    public SpaceType Type { get; set; }
    public int BookingCount { get; set; }
    public int Hours { get; set; }
    public decimal Revenue { get; set; }
}
