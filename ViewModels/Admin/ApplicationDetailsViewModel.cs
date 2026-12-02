using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Admin;

public class ApplicationDetailsViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public List<string> PhotoUrls { get; set; } = new();
    public List<string> Amenities { get; set; } = new();
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int SharedDeskCount { get; set; }
    public int PrivateOfficeCount { get; set; }
    public int MeetingRoomCount { get; set; }

    public string ApplicantName { get; set; } = string.Empty;
    public string ApplicantEmail { get; set; } = string.Empty;
    public string? ApplicantPhone { get; set; }

    public ApplicationStatus Status { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime? SubmittedAt { get; set; }
    public DateTime? ReviewedAt { get; set; }
    public string? ReviewedByName { get; set; }

    // Last revision note, if the application was sent back before
    public string? PreviousReviewNote { get; set; }
    public DateTime? PreviousReviewedAt { get; set; }

    public Guid? VenueId { get; set; }

    public bool CanReview => Status == ApplicationStatus.Pending;
}
