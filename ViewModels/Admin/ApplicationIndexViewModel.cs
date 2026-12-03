using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Admin;

// Drafts are not shown
public class ApplicationIndexViewModel
{
    // null = all
    public ApplicationStatus? Status { get; set; }

    public int PendingCount { get; set; }

    public List<ApplicationListItemViewModel> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
