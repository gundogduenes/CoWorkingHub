namespace CoWorkingHub.ViewModels.Bookings;

public class BookingDetailsViewModel : BookingListItemViewModel
{
    public Guid VenueId { get; set; }
    public string Address { get; set; } = string.Empty;

    // Only for a confirmed booking
    public string? WifiName { get; set; }
    public string? WifiPassword { get; set; }
    public decimal HourlyPrice { get; set; }
    public string? CardBrand { get; set; }
    public string? CardLast4 { get; set; }

    // Hours paid by the company package
    public int CoveredHours { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public DateTime? CheckedOutAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public int FreeCancellationHours { get; set; }
    public int LateCancellationRefundPercent { get; set; }

    // Confirmed and not started yet
    public bool CanCancel { get; set; }
    public bool IsFreeCancellation { get; set; }
    public DateTime FreeCancellationUntil { get; set; }

    // What the customer gets back if they cancel now
    public decimal CancelRefundAmount { get; set; }
}
