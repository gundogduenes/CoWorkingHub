namespace CoWorkingHub.ViewModels.Companies;

public class MyInvitationItemViewModel
{
    public Guid Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string InvitedByName { get; set; } = string.Empty;
    public decimal? MonthlySpendingLimit { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}
