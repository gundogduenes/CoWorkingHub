using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

public class VenueApplication
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid ApplicantId { get; set; }
    public User Applicant { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string Description { get; set; } = default!;
    public string Address { get; set; } = default!;
    public string City { get; set; } = default!;
    public string District { get; set; } = default!;
    public string Phone { get; set; } = default!;
    public string Email { get; set; } = default!;
    public List<string> PhotoUrls { get; set; } = new();
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int SharedDeskCount { get; set; }
    public int PrivateOfficeCount { get; set; }
    public int MeetingRoomCount { get; set; }
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Draft;
    public string? ReviewNote { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public Guid? ReviewedById { get; set; }
    public User? ReviewedBy { get; set; }
    public Guid? VenueId { get; set; }
    public Venue? Venue { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Amenity> Amenities { get; set; } = new List<Amenity>();
}
