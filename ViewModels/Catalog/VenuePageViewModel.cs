using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.ViewModels.Catalog;

public class VenuePageViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> PhotoUrls { get; set; } = new();
    public List<string> Amenities { get; set; } = new();
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int FreeCancellationHours { get; set; }
    public int LateCancellationRefundPercent { get; set; }

    // Monday to Sunday
    public List<WorkingDayViewModel> WorkingDays { get; set; } = new();

    public List<CatalogZoneViewModel> Zones { get; set; } = new();

    // Not live; only its staff and the admin can see it
    public bool IsPreview { get; set; }
}
