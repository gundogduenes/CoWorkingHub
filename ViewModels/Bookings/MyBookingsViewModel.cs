using CoWorkingHub.ViewModels.CheckIns;

namespace CoWorkingHub.ViewModels.Bookings;

public class MyBookingsViewModel
{
    // upcoming, past or cancelled
    public string Tab { get; set; } = "upcoming";

    public int UpcomingCount { get; set; }
    public int PastCount { get; set; }
    public int CancelledCount { get; set; }

    public List<BookingListItemViewModel> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;

    // Ongoing or next upcoming booking, null if none
    public BookingListItemViewModel? NextBooking { get; set; }

    // Inside, on a break or outside
    public CheckInPageViewModel CheckIn { get; set; } = new();

    // Check-in opens a little before the next booking starts
    public DateTime? CheckInOpensAt { get; set; }
}
