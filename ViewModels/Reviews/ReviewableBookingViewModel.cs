namespace CoWorkingHub.ViewModels.Reviews;

// The user's latest booking at a venue that can still be rated; times are in Turkey time
public class ReviewableBookingViewModel
{
    public Guid BookingId { get; set; }
    public string SpaceName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
}
