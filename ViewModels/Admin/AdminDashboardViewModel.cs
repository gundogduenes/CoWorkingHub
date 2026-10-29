namespace CoWorkingHub.ViewModels.Admin;

public class AdminDashboardViewModel
{
    public int LiveVenueCount { get; set; }
    public int PendingApplicationCount { get; set; }
    public int UserCount { get; set; }
    public int MonthBookingCount { get; set; }
    public decimal MonthCommission { get; set; }

    // Last 30 days
    public List<string> ChartLabels { get; set; } = new();
    public List<decimal> ChartCommission { get; set; } = new();
}
