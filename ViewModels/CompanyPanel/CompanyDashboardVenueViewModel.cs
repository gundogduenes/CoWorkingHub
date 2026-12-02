namespace CoWorkingHub.ViewModels.CompanyPanel;

// One venue of the company on the dashboard: a subscription, bookings this month or someone inside
public class CompanyDashboardVenueViewModel
{
    public Guid VenueId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? PhotoUrl { get; set; }

    // Null when the company has no package here (card bookings only)
    public string? PackageName { get; set; }
    public string? Color { get; set; }
    public DateOnly? EndDate { get; set; }
    public bool AutoRenew { get; set; }
    public List<string> Desks { get; set; } = new();
    public List<string> Offices { get; set; } = new();

    public int DeskTotal { get; set; }
    public int DesksInUse { get; set; }
    public int RoomHoursTotal { get; set; }
    public int RoomHoursLeft { get; set; }
    public decimal SpentThisMonth { get; set; }
    public int InsideCount { get; set; }
}
