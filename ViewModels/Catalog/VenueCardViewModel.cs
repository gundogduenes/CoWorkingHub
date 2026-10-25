using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Catalog;

public class VenueCardViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string? CoverPhotoUrl { get; set; }
    public List<string> Amenities { get; set; } = new();

    // Of the spaces that match the filters
    public decimal MinHourlyPrice { get; set; }
    public List<SpaceType> SpaceTypes { get; set; } = new();
}
