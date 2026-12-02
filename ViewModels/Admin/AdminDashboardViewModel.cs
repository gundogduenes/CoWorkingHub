namespace CoWorkingHub.ViewModels.Admin;

public class AdminDashboardViewModel
{
    public decimal MonthCommission { get; set; }
    public decimal LastMonthCommission { get; set; }

    public int VenueCount { get; set; }
    public int LiveVenueCount { get; set; }
    public int OfflineVenueCount { get; set; }
    public int SuspendedVenueCount { get; set; }

    public int CompanyCount { get; set; }
    public int CompaniesWithPackageCount { get; set; }

    public int PendingApplicationCount { get; set; }
    public List<ApplicationListItemViewModel> PendingApplications { get; set; } = new();

    // This month, by net amount
    public List<AdminRevenueVenueItemViewModel> TopVenues { get; set; } = new();

    // Last 30 days
    public List<string> ChartLabels { get; set; } = new();
    public List<decimal> ChartCommission { get; set; } = new();
}
