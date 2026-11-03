namespace CoWorkingHub.ViewModels.Bookings;

// Shown when the user's company can pay for the booking
public class CompanyPaymentViewModel
{
    public string CompanyName { get; set; } = string.Empty;

    // Null for desks
    public int? PackageHoursLeft { get; set; }

    // Free, company payment only
    public bool IsReservedDesk { get; set; }

    // Null = no limit
    public decimal? SpendingLimitLeft { get; set; }

    public bool HasCard { get; set; }
}
