namespace CoWorkingHub.ViewModels.CompanyPanel;

public class CompanySpendingViewModel
{
    // First day of the month
    public DateOnly Month { get; set; }
    public DateOnly PreviousMonth { get; set; }

    // Null when the next month is in the future
    public DateOnly? NextMonth { get; set; }

    // Charged minus refunds
    public decimal TotalSpent { get; set; }
    public int TotalCoveredHours { get; set; }
    public int BookingCount { get; set; }

    public List<MemberSpendingViewModel> Members { get; set; } = new();

    // Newest first
    public List<CompanyBookingItemViewModel> Bookings { get; set; } = new();
}
