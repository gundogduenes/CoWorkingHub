namespace CoWorkingHub.ViewModels.CompanyPanel;

public class CompanyDashboardViewModel
{
    public string Name { get; set; } = string.Empty;
    public int MemberCount { get; set; }
    public int PendingInvitationCount { get; set; }
    public DateTime CreatedAt { get; set; }
    public int PackageCount { get; set; }

    // Banner photo: the chosen venue, or the venue of the package with the most desks
    public string? BannerPhotoUrl { get; set; }

    public List<CompanyDashboardVenueViewModel> Venues { get; set; } = new();

    // Venue chosen in the venue switch; null = all venues
    public CompanyDashboardVenueViewModel? Selected { get; set; }

    // Numbers of the chosen venue, or of all venues
    public decimal SpentThisMonth { get; set; }
    public int RoomHoursLeft { get; set; }
    public int RoomHoursTotal { get; set; }
    public int DesksInUse { get; set; }
    public int DeskTotal { get; set; }
    public List<CompanyRecentBookingViewModel> RecentBookings { get; set; } = new();
    public List<CompanyRecentBookingViewModel> UpcomingBookings { get; set; } = new();

    // Members checked in right now (first 5) and their total
    public List<CompanyCheckedInViewModel> CheckedIn { get; set; } = new();
    public int CheckedInCount { get; set; }

    // Spending of the last 6 months
    public List<string> ChartLabels { get; set; } = new();
    public List<decimal> ChartSpending { get; set; } = new();
}
