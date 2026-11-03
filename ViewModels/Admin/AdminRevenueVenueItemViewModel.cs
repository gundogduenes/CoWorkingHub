namespace CoWorkingHub.ViewModels.Admin;

public class AdminRevenueVenueItemViewModel
{
    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public int BookingCount { get; set; }
    public int SubscriptionCount { get; set; }
    public decimal SubscriptionAmount { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal RefundAmount { get; set; }
    public decimal NetAmount { get; set; }
    public decimal CommissionAmount { get; set; }
}
