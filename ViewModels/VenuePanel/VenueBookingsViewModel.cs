namespace CoWorkingHub.ViewModels.VenuePanel;

public class VenueBookingsViewModel
{
    public string Tab { get; set; } = "upcoming";
    public int UpcomingCount { get; set; }
    public int PastCount { get; set; }
    public int CancelledCount { get; set; }

    // Filters
    public DateOnly? Date { get; set; }
    public Guid? SpaceId { get; set; }
    public List<SpaceOptionViewModel> Spaces { get; set; } = new();

    public List<VenueBookingItemViewModel> Items { get; set; } = new();
    public int Page { get; set; }
    public int TotalPages { get; set; }
    public bool IsManager { get; set; }
}
