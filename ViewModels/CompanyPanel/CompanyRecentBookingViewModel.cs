namespace CoWorkingHub.ViewModels.CompanyPanel;

public class CompanyRecentBookingViewModel
{
    public string MemberName { get; set; } = string.Empty;
    public string SpaceName { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public decimal Amount { get; set; }
    public int CoveredHours { get; set; }
}
