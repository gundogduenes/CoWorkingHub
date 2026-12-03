namespace CoWorkingHub.ViewModels.Admin;

// Dates are Türkiye days, both inclusive
public class AdminRevenueViewModel
{
    public DateOnly From { get; set; }
    public DateOnly To { get; set; }

    public decimal GrossAmount { get; set; }
    public decimal RefundAmount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal CommissionAmount { get; set; }
    public decimal VenueAmount { get; set; }
    public int BookingCount { get; set; }

    public decimal BookingAmount { get; set; }
    public decimal BookingCommission { get; set; }
    public int SubscriptionCount { get; set; }
    public decimal SubscriptionAmount { get; set; }
    public decimal SubscriptionCommission { get; set; }

    public List<AdminRevenueVenueItemViewModel> Venues { get; set; } = new();

    // Venues on the current page of the table
    public List<AdminRevenueVenueItemViewModel> PageVenues { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
