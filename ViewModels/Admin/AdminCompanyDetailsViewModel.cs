using CoWorkingHub.ViewModels.CompanyPanel;

namespace CoWorkingHub.ViewModels.Admin;

public class AdminCompanyDetailsViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? TaxNumber { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public int PendingInvitationCount { get; set; }
    public List<CompanyMemberViewModel> Members { get; set; } = new();
}
