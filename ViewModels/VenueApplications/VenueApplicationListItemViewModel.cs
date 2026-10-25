using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenueApplications;

public class VenueApplicationListItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public ApplicationStatus Status { get; set; }
    public string? ReviewNote { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? SubmittedAt { get; set; }

    public bool CanEdit => Status is ApplicationStatus.Draft or ApplicationStatus.RevisionRequested;
}
