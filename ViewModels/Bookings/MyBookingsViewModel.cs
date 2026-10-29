namespace CoWorkingHub.ViewModels.Bookings;

public class MyBookingsViewModel
{
    // upcoming, past or cancelled
    public string Tab { get; set; } = "upcoming";

    public int UpcomingCount { get; set; }
    public int PastCount { get; set; }
    public int CancelledCount { get; set; }

    public List<BookingListItemViewModel> Items { get; set; } = new();
}
