using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.CompanyPanel;

public class CompanyInvitationViewModel
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public decimal? MonthlySpendingLimit { get; set; }

    // Pending invitations past their date come as Expired
    public InvitationStatus Status { get; set; }
    public string InvitedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime? RespondedAt { get; set; }
}
