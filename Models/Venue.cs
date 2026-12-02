using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

public class Venue
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Name { get; set; } = default!;
    public string Description { get; set; } = default!;
    public string Address { get; set; } = default!;
    public string City { get; set; } = default!;
    public string District { get; set; } = default!;
    public string Phone { get; set; } = default!;
    public string Email { get; set; } = default!;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public List<string> PhotoUrls { get; set; } = new();
    public string? WifiName { get; set; }
    public int? WifiSpeedMbps { get; set; }
    public string? WifiPassword { get; set; }
    public string TimeZoneId { get; set; } = "Europe/Istanbul";
    public VenueStatus Status { get; set; } = VenueStatus.Inactive;
    public string? SuspensionReason { get; set; }
    public DateTime? PublishedAt { get; set; }
    public int FreeCancellationHours { get; set; } = 24;
    public int LateCancellationRefundPercent { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<WorkingHour> WorkingHours { get; set; } = new List<WorkingHour>();
    public ICollection<Zone> Zones { get; set; } = new List<Zone>();
    public ICollection<Space> Spaces { get; set; } = new List<Space>();
    public ICollection<VenueStaff> Staff { get; set; } = new List<VenueStaff>();
    public ICollection<Package> Packages { get; set; } = new List<Package>();
    public ICollection<KioskDevice> KioskDevices { get; set; } = new List<KioskDevice>();
    public ICollection<Amenity> Amenities { get; set; } = new List<Amenity>();
}
