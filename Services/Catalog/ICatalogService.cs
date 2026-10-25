using CoWorkingHub.ViewModels.Catalog;

namespace CoWorkingHub.Services.Catalog;

// Venue search and venue pages on the customer site
public interface ICatalogService
{
    Task<List<string>> GetCitiesAsync();

    Task<VenueIndexViewModel> SearchAsync(VenueSearchViewModel search);

    // Null if the venue is not live and the user is not its staff or the admin
    Task<VenuePageViewModel?> GetVenuePageAsync(Guid venueId, Guid? userId, bool isAdmin);
}
