using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Catalog;

// Desks of a zone with the same settings, booked as one pool
public class CatalogDeskPoolViewModel
{
    // A desk of the pool; the booking link uses it
    public Guid SpaceId { get; set; }
    public string FirstDeskName { get; set; } = string.Empty;
    public string LastDeskName { get; set; } = string.Empty;
    public int DeskCount { get; set; }
    public string? Description { get; set; }
    public int Capacity { get; set; }
    public decimal HourlyPrice { get; set; }
    public CustomerAccess Access { get; set; }
    public int MinBookingHours { get; set; }
    public int? MaxBookingHours { get; set; }

    // True when every desk of the pool is under maintenance
    public bool IsUnderMaintenance { get; set; }

    // At least one desk of the pool is free on the chosen day
    public bool IsAvailable { get; set; }
    public List<string> PhotoUrls { get; set; } = new();
}
