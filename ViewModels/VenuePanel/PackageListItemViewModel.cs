using CoWorkingHub.ViewModels.Catalog;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class PackageListItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Color { get; set; } = string.Empty;
    public int MeetingRoomHoursPerMonth { get; set; }
    public int PrivateOfficeCount { get; set; }
    public int DeskCount { get; set; }
    public bool IsActive { get; set; }
    public int ActiveSubscriptionCount { get; set; }
    public List<PackagePriceOptionViewModel> Prices { get; set; } = new();
}
