namespace CoWorkingHub.Models;

public class Company
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string Name { get; set; } = default!;
    public string? TaxNumber { get; set; }
    public DateTime? ClosedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CompanyMembership> Memberships { get; set; } = new List<CompanyMembership>();
    public ICollection<Invitation> Invitations { get; set; } = new List<Invitation>();
    public ICollection<Subscription> Subscriptions { get; set; } = new List<Subscription>();
}
