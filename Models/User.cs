namespace CoWorkingHub.Models;

public class User
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public string FirstName { get; set; } = default!;
    public string LastName { get; set; } = default!;
    public string Email { get; set; } = default!;
    public string PasswordHash { get; set; } = default!;
    public string? Phone { get; set; }
    public bool IsSystemAdmin { get; set; }
    public int AuthVersion { get; set; } = 1;
    public DateTime? EmailConfirmedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public string FullName => $"{FirstName} {LastName}";

    public ICollection<CompanyMembership> CompanyMemberships { get; set; } = new List<CompanyMembership>();
    public ICollection<VenueStaff> VenueRoles { get; set; } = new List<VenueStaff>();
    public ICollection<Notification> Notifications { get; set; } = new List<Notification>();
}
