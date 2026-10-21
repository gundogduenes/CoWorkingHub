using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

public class Invitation
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = default!;
    public Guid InvitedById { get; set; }
    public User InvitedBy { get; set; } = default!;
    public string Email { get; set; } = default!;
    public decimal? MonthlySpendingLimit { get; set; }
    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
