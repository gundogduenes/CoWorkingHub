using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Bookings;

// Times are in the venue's time
public class BookingListItemViewModel
{
    public Guid Id { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string SpaceName { get; set; } = string.Empty;
    public SpaceType SpaceType { get; set; }
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string? CoverPhotoUrl { get; set; }
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public int TotalHours { get; set; }

    // Private office rental; null for hourly bookings
    public int? RentalMonths { get; set; }
    public decimal? MonthlyPrice { get; set; }
    public decimal ChargedAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public BookingStatus Status { get; set; }
    public bool PaidByCompany { get; set; }
    public string? CompanyName { get; set; }

    // The review of this booking; CanReview while it can still be rated
    public int? ReviewRating { get; set; }
    public string? ReviewComment { get; set; }
    public bool CanReview { get; set; }
}
