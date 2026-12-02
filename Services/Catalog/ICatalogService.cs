using CoWorkingHub.ViewModels.Catalog;
using CoWorkingHub.ViewModels.Home;

namespace CoWorkingHub.Services.Catalog;

// Venue search and venue pages on the customer site
public interface ICatalogService
{
    Task<List<string>> GetCitiesAsync();

    Task<VenueIndexViewModel> SearchAsync(VenueSearchViewModel search);

    // Live venues with the most bookings, for the home page
    Task<List<PopularVenueViewModel>> GetPopularVenuesAsync(int count);

    // Null if the venue is not live and the user is not its staff or the admin; the spaces show if they are free on the date
    Task<VenuePageViewModel?> GetVenuePageAsync(Guid venueId, Guid? userId, bool isAdmin, DateOnly? date);
}
