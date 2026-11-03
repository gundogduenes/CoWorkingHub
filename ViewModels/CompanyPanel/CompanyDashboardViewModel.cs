namespace CoWorkingHub.ViewModels.CompanyPanel;

public class CompanyDashboardViewModel
{
    public string Name { get; set; } = string.Empty;
    public int MemberCount { get; set; }
    public int AdminCount { get; set; }
    public int PendingInvitationCount { get; set; }
    public int ActiveSubscriptionCount { get; set; }
    public DateTime CreatedAt { get; set; }
}
