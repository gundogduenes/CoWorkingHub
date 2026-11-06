using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

// Invitation to join a venue's staff; the email may not have an account yet
public class StaffInvitation
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid VenueId { get; set; }
    public Venue Venue { get; set; } = default!;
    public Guid InvitedById { get; set; }
    public User InvitedBy { get; set; } = default!;
    public string Email { get; set; } = default!;
    public InvitationStatus Status { get; set; } = InvitationStatus.Pending;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RespondedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
