using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class VenueBookingDetailsViewModel
{
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string SpaceName { get; set; } = string.Empty;
    public string? ZoneName { get; set; }
    public SpaceType SpaceType { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public int TotalHours { get; set; }
    public string? CompanyName { get; set; }
    public decimal ChargedAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public int CoveredHours { get; set; }
    public BookingStatus Status { get; set; }

    // Time inside, from all check-ins of the booking
    public int InsideMinutes { get; set; }
    public int BreakMinutes { get; set; }
    public bool HasCheckIn { get; set; }

    public List<BookingActivityItemViewModel> Activities { get; set; } = new();
}
