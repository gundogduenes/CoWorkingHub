using CoWorkingHub.ViewModels.Reviews;

namespace CoWorkingHub.ViewModels.Admin;

public class AdminReviewIndexViewModel
{
    public string? Query { get; set; }

    // null = all
    public int? Rating { get; set; }

    public int TotalCount { get; set; }

    public List<VenueReviewItemViewModel> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
