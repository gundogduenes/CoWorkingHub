using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.CompanyPanel;

public class CompanyBookingItemViewModel
{
    public Guid Id { get; set; }
    public DateOnly Date { get; set; }
    public int StartHour { get; set; }
    public int EndHour { get; set; }
    public Guid UserId { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
    public string SpaceName { get; set; } = string.Empty;
    public SpaceType SpaceType { get; set; }
    public int TotalHours { get; set; }

    // Private office rental: months and the last day; null for hourly bookings
    public int? RentalMonths { get; set; }
    public DateOnly? RentalEndDate { get; set; }
    public int CoveredHours { get; set; }
    public decimal ChargedAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public BookingStatus Status { get; set; }
}
