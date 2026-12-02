namespace CoWorkingHub.ViewModels.VenuePanel;

public class VenueRevenuePaymentViewModel
{
    // Türkiye time
    public DateTime Date { get; set; }

    // Customer, or the company for a package
    public string Name { get; set; } = string.Empty;

    // Company that paid a member's booking
    public string? CompanyName { get; set; }

    // Booking, Package or Refund
    public string Type { get; set; } = string.Empty;

    // Negative on refunds
    public decimal Paid { get; set; }
    public decimal Commission { get; set; }
    public decimal Net { get; set; }
}
