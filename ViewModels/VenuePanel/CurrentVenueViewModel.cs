using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

// The venue chosen in the panel, and the user's role there
public class CurrentVenueViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public VenueStatus Status { get; set; }
    public VenueStaffRole Role { get; set; }
    public bool IsPublished { get; set; }

    // For the venue picker
    public List<VenueOptionViewModel> Venues { get; set; } = new();

    public bool IsManager => Role == VenueStaffRole.Manager;
}
