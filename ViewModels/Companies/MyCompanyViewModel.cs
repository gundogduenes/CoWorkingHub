using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Companies;

public class MyCompanyViewModel
{
    public bool HasCompany { get; set; }
    public string? CompanyName { get; set; }
    public CompanyRole? Role { get; set; }

    // null = no limit
    public decimal? MonthlySpendingLimit { get; set; }
    public DateTime? JoinedAt { get; set; }

    public bool CanAddCompany { get; set; }
    public int PendingInvitationCount { get; set; }
}
