using CoWorkingHub.Models;

namespace CoWorkingHub.Services.Bookings;

// What a company member's company pays for one booking day
public class CompanyPaymentOption
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    // Null for a private office rental: it doesn't use a package
    public Subscription? Subscription { get; set; }

    // Null for desks
    public int? PackageHoursLeft { get; set; }

    public bool IsReservedDesk { get; set; }

    // Null = no limit
    public decimal? SpendingLimitLeft { get; set; }

    // Default valid card of the company
    public PaymentMethod? Card { get; set; }
}
