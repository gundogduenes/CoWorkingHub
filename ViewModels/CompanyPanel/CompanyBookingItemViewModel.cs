using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.CompanyPanel;

public class CompanyBookingItemViewModel
{
    public Guid Id { get; set; }
    public DateOnly Date { get; set; }
    public int StartHour { get; set; }
    public int EndHour { get; set; }
    public string MemberName { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
    public string SpaceName { get; set; } = string.Empty;
    public SpaceType SpaceType { get; set; }
    public int TotalHours { get; set; }
    public int CoveredHours { get; set; }
    public decimal ChargedAmount { get; set; }
    public decimal RefundedAmount { get; set; }
    public BookingStatus Status { get; set; }
}
