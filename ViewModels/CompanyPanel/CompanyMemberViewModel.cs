using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.CompanyPanel;

public class CompanyMemberViewModel
{
    // Membership id
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public CompanyRole Role { get; set; }
    public decimal? MonthlySpendingLimit { get; set; }
    public decimal SpentThisMonth { get; set; }
    public DateTime JoinedAt { get; set; }
    public bool IsMe { get; set; }
}
