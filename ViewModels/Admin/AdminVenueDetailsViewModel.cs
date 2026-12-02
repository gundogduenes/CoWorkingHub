using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.Reviews;

namespace CoWorkingHub.ViewModels.Admin;

public class AdminVenueDetailsViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? CoverPhotoUrl { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public VenueStatus Status { get; set; }
    public string? SuspensionReason { get; set; }
    public DateTime? PublishedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public int ZoneCount { get; set; }
    public int DeskCount { get; set; }
    public int MeetingRoomCount { get; set; }
    public int PrivateOfficeCount { get; set; }
    public decimal MonthRevenue { get; set; }
    public decimal MonthCommission { get; set; }
    public decimal TotalRevenue { get; set; }
    public decimal TotalCommission { get; set; }
    public List<VenueStaffItemViewModel> Staff { get; set; } = new();

    // Average score and the count of each star, 5 to 1
    public ReviewSummaryViewModel ReviewSummary { get; set; } = new();
    public int[] StarCounts { get; set; } = new int[5];
}
