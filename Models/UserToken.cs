using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

// Single-use link or code sent by email (verify email, reset password, delete account)
public class UserToken
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;
    public UserTokenPurpose Purpose { get; set; }

    // The SHA-256 hash of the token, not the token itself
    public string TokenHash { get; set; } = default!;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }

    // Wrong codes typed for this token
    public int FailedAttempts { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
