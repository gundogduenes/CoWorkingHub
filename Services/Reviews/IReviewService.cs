using CoWorkingHub.ViewModels.Admin;
using CoWorkingHub.ViewModels.Bookings;
using CoWorkingHub.ViewModels.Home;
using CoWorkingHub.ViewModels.Reviews;
using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Reviews;

// Venue reviews, written after a finished booking
public interface IReviewService
{
    // A finished booking can be rated once, within 7 days of its end
    Task<ServiceResult> AddVenueReviewAsync(Guid userId, Guid bookingId, int rating, string? comment);

    // The user's latest booking at the venue that can still be rated; null when there is none
    Task<ReviewableBookingViewModel?> GetReviewableBookingAsync(Guid userId, Guid venueId);

    // Sets the review fields of the user's bookings
    Task SetBookingReviewsAsync(List<BookingListItemViewModel> bookings);

    Task<ReviewSummaryViewModel> GetVenueSummaryAsync(Guid venueId);

    // Review count per star; index 0 = 1 star ... index 4 = 5 stars
    Task<int[]> GetStarCountsAsync(Guid venueId);

    // Average and count for each venue, for the catalog cards
    Task<Dictionary<Guid, ReviewSummaryViewModel>> GetVenueSummariesAsync(List<Guid> venueIds);

    // All reviews of a venue for the venue page, newest first; rating null = all
    Task<List<VenueReviewItemViewModel>> GetVenueReviewsAsync(Guid venueId, int? rating);

    // All venue reviews on the platform, for the home page
    Task<ReviewSummaryViewModel> GetAllVenuesSummaryAsync();

    // Newest 5 star reviews with a comment, for the home page
    Task<List<HomeReviewViewModel>> GetFeaturedAsync(int count);

    // Venue panel reviews page
    Task<VenueReviewsViewModel> GetVenuePanelAsync(Guid venueId, int? rating, int page);

    // Admin reviews page
    Task<AdminReviewIndexViewModel> GetAdminListAsync(string? query, int? rating, int page);

    Task<ServiceResult> DeleteAsync(Guid reviewId);
}
