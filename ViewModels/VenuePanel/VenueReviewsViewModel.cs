using CoWorkingHub.ViewModels.Reviews;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class VenueReviewsViewModel
{
    public ReviewSummaryViewModel Summary { get; set; } = new();

    // Index 0 = 1 star ... index 4 = 5 stars
    public int[] StarCounts { get; set; } = new int[5];

    // null = all
    public int? Rating { get; set; }

    public List<VenueReviewItemViewModel> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
