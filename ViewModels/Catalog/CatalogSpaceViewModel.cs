using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Catalog;

public class CatalogSpaceViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public SpaceType Type { get; set; }
    public int Capacity { get; set; }
    public decimal HourlyPrice { get; set; }

    // Private offices only
    public decimal? MonthlyPrice { get; set; }
    public CustomerAccess Access { get; set; }
    public int MinBookingHours { get; set; }
    public int? MaxBookingHours { get; set; }
    public bool IsUnderMaintenance { get; set; }

    // Free on the chosen day of the venue page
    public bool IsAvailable { get; set; }
    public List<string> PhotoUrls { get; set; } = new();
}
