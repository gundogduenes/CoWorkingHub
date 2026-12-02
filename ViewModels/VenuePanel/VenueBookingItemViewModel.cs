using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

// Times are in the venue's time; EndHour 24 is midnight
public class VenueBookingItemViewModel
{
    public Guid Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;

    // Set when the company paid
    public string? CompanyName { get; set; }
    public string SpaceName { get; set; } = string.Empty;
    public string? ZoneName { get; set; }
    public SpaceType SpaceType { get; set; }
    public DateOnly Date { get; set; }
    public int StartHour { get; set; }
    public int EndHour { get; set; }
    public int TotalHours { get; set; }

    // Private office rental: months and the last day; null for hourly bookings
    public int? RentalMonths { get; set; }
    public DateOnly? RentalEndDate { get; set; }
    public decimal ChargedAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public BookingStatus Status { get; set; }
    public string? CancelReason { get; set; }
    public DateTime? CancelledAt { get; set; }
    public bool CanCancel { get; set; }
    public bool CanTransfer { get; set; }
    public string? TransferredFromSpaceName { get; set; }
}
