using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class VenueDashboardViewModel
{
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string? CoverPhotoUrl { get; set; }
    public int PhotoCount { get; set; }
    public VenueStatus Status { get; set; }
    public string? SuspensionReason { get; set; }
    public bool IsPublished { get; set; }

    public bool HasWorkingHours { get; set; }
    public int ZoneCount { get; set; }
    public int SpaceCount { get; set; }
    public int StaffCount { get; set; }

    public bool HasPhoto { get; set; }
    public bool HasOpenDay { get; set; }
    public int ActivePricedSpaceCount { get; set; }
    public bool CanGoLive { get; set; }

    public int FreeCancellationHours { get; set; }
    public int LateCancellationRefundPercent { get; set; }

    // Stats of a published venue
    public int TodayBookingCount { get; set; }
    public int UpcomingBookingCount { get; set; }
    public int MonthBookingCount { get; set; }
    public decimal MonthRevenue { get; set; }
    public decimal MonthRevenueAfterCommission { get; set; }
    public int ActiveSubscriberCount { get; set; }
    public int InsideNowCount { get; set; }
    public int OnBreakCount { get; set; }

    // e.g. "08:00 - 22:00"; null when closed today
    public string? TodayHours { get; set; }

    // Occupancy from bookings
    public int BusyNowCount { get; set; }
    public int BookableSpaceCount { get; set; }
    public int TodayOccupancyPercent { get; set; }
    public List<TodayBookingViewModel> TodayBookings { get; set; } = new();
    public List<DashboardZoneViewModel> SpaceZones { get; set; } = new();
    public List<DashboardKioskViewModel> Kiosks { get; set; } = new();

    // Last 30 days
    public List<string> ChartLabels { get; set; } = new();
    public List<int> ChartBookings { get; set; } = new();
    public List<decimal> ChartRevenue { get; set; } = new();
    public List<decimal> ChartRevenueAfterCommission { get; set; } = new();
}
