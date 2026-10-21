namespace CoWorkingHub.Models;

public class RefreshToken
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;

    // Chain of tokens from the same sign-in; if theft is detected, the whole chain is revoked
    public Guid SessionId { get; set; }

    // The SHA-256 hash of the token, not the token itself
    public string TokenHash { get; set; } = default!;
    public int AuthVersion { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public Guid? ReplacedByTokenId { get; set; }
    public RefreshToken? ReplacedByToken { get; set; }

    public bool IsActive => RevokedAt is null && ExpiresAt > DateTime.UtcNow;
}
