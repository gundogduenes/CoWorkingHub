using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Catalog;

// Search filters from the query string; empty = no filter
public class VenueSearchViewModel
{
    public string? Query { get; set; }

    public string? City { get; set; }

    public string? District { get; set; }

    public DateOnly? Date { get; set; }

    public SpaceType? Type { get; set; }

    public int? People { get; set; }

    // A venue must have all of them
    public List<string> Amenities { get; set; } = new();

    public VenueSort Sort { get; set; } = VenueSort.Newest;

    public int Page { get; set; } = 1;
}
