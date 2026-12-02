using CoWorkingHub.ViewModels.Reviews;
using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.ViewModels.Catalog;

public class VenuePageViewModel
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
    public List<AmenityViewModel> Amenities { get; set; } = new();
    public int? WifiSpeedMbps { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public int FreeCancellationHours { get; set; }
    public int LateCancellationRefundPercent { get; set; }

    // Monday to Sunday
    public List<WorkingDayViewModel> WorkingDays { get; set; } = new();

    public List<CatalogZoneViewModel> Zones { get; set; } = new();

    // Active packages, cheapest first
    public List<CatalogPackageViewModel> Packages { get; set; } = new();

    // Signed in as a company admin
    public bool CanSubscribe { get; set; }

    // The company's current package here; null when there is none
    public VenueCompanySubscriptionViewModel? CompanySubscription { get; set; }

    // Not live; only its staff and the admin can see it
    public bool IsPreview { get; set; }

    // The user may book "Corporate members only" spaces here
    public bool CanBookCorporateOnly { get; set; }

    // Only company members can rent private offices
    public bool CanRentOffice { get; set; }

    // Day the availability of the spaces is shown for, and the days that can be chosen
    public DateOnly Date { get; set; }
    public DateOnly MinDate { get; set; }
    public DateOnly MaxDate { get; set; }
    public List<DayOfWeek> ClosedDays { get; set; } = new();
    public List<DateOnly> FullDays { get; set; } = new();

    public ReviewSummaryViewModel ReviewSummary { get; set; } = new();

    // Index 0 = 1 star ... index 4 = 5 stars
    public int[] StarCounts { get; set; } = new int[5];

    // The user's latest booking here that can still be rated
    public ReviewableBookingViewModel? ReviewableBooking { get; set; }

    // Star filter of the review list; null = all
    public int? ReviewRating { get; set; }

    // Newest reviews
    public List<VenueReviewItemViewModel> Reviews { get; set; } = new();
}
