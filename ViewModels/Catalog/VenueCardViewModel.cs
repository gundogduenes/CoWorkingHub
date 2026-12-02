using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Catalog;

public class VenueCardViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string? CoverPhotoUrl { get; set; }
    public List<string> PhotoUrls { get; set; } = new();
    public List<string> Amenities { get; set; } = new();
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    // Of the spaces that match the filters
    public decimal MinHourlyPrice { get; set; }
    public List<SpaceType> SpaceTypes { get; set; } = new();

    public double AverageRating { get; set; }
    public int ReviewCount { get; set; }

    // Date of the search; the venue page opens on it
    public DateOnly? Date { get; set; }
}
