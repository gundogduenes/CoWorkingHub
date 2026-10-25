using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenueApplications;

public class VenueApplicationIndexViewModel
{
    // Null if the user can apply, otherwise the reason
    public string? ApplyBlockedReason { get; set; }

    // null = all
    public ApplicationStatus? Status { get; set; }

    public List<VenueApplicationListItemViewModel> Applications { get; set; } = new();
}
