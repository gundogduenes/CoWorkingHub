using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Venues;

// Which venues a user works at, checked against the database
public interface IVenueAccessService
{
    // Null if the user is not venue staff
    Task<CurrentVenueViewModel?> GetCurrentAsync(Guid userId, Guid? preferredVenueId);

    Task<bool> IsManagerAsync(Guid userId, Guid venueId);
}
