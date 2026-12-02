using CoWorkingHub.ViewModels.Reviews;

namespace CoWorkingHub.ViewModels.Home;

public class HomeIndexViewModel
{
    // Cities with live venues, for the search form
    public List<string> Cities { get; set; } = new();

    // Top venues by booking count
    public List<PopularVenueViewModel> PopularVenues { get; set; } = new();

    // All venue reviews on the platform
    public ReviewSummaryViewModel ReviewSummary { get; set; } = new();

    // Newest 5 star reviews with a comment
    public List<HomeReviewViewModel> FeaturedReviews { get; set; } = new();
}
