using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

public class CompanyMembership
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = default!;
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;
    public CompanyRole Role { get; set; }
    public decimal? MonthlySpendingLimit { get; set; }
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? EndedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsActive => EndedAt is null;
}
