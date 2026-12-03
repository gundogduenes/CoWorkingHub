using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Admin;

public class AdminVenueIndexViewModel
{
    // null = all
    public VenueStatus? Status { get; set; }

    public string? Query { get; set; }

    public int ActiveCount { get; set; }

    public int InactiveCount { get; set; }

    public int SuspendedCount { get; set; }

    public List<AdminVenueListItemViewModel> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
