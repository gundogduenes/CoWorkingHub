using CoWorkingHub.Models.Enums;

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
    public int SpaceCount { get; set; }
    public List<VenueStaffItemViewModel> Staff { get; set; } = new();
}
