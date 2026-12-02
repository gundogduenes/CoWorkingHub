using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Reports;

// Revenue page of the venue panel
public interface IVenueRevenueService
{
    Task<VenueRevenueViewModel> GetRevenueAsync(Guid venueId, string? period, int page);
}
