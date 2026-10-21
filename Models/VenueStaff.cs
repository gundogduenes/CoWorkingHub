using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

public class VenueStaff
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid VenueId { get; set; }
    public Venue Venue { get; set; } = default!;
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;
    public VenueStaffRole Role { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
