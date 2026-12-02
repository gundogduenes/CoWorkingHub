namespace CoWorkingHub.ViewModels.Catalog;

public class VenueIndexViewModel
{
    public VenueSearchViewModel Search { get; set; } = new();

    // Only cities and districts that have live venues
    public List<string> Cities { get; set; } = new();

    public List<string> Districts { get; set; } = new();

    public Dictionary<string, List<string>> DistrictsByCity { get; set; } = new();

    public List<VenueCardViewModel> Venues { get; set; } = new();

    // Every venue that matches the filters (all pages), for the map
    public List<VenueMapPinViewModel> MapPins { get; set; } = new();

    public int TotalCount { get; set; }

    public int Page { get; set; }

    public int TotalPages { get; set; }

    public int PageSize { get; set; }
}
