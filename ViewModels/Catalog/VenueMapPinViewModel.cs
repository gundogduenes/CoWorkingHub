namespace CoWorkingHub.ViewModels.Catalog;

// One price pin on the search results map
public class VenueMapPinViewModel
{
    public Guid Id { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public decimal MinHourlyPrice { get; set; }
}
