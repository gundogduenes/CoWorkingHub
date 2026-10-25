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
}
