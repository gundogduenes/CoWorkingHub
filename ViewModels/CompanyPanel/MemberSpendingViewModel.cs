namespace CoWorkingHub.ViewModels.CompanyPanel;

public class MemberSpendingViewModel
{
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;

    // Null = no limit
    public decimal? MonthlySpendingLimit { get; set; }

    public decimal Spent { get; set; }
    public int CoveredHours { get; set; }
    public int BookingCount { get; set; }
}
