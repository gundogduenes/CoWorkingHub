namespace CoWorkingHub.Models;

public class Package
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid VenueId { get; set; }
    public Venue Venue { get; set; } = default!;
    public string Name { get; set; } = default!;
    public string? Description { get; set; }
    public int DurationMonths { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; } = true;
    public string Color { get; set; } = "#0f766e";
    public int MeetingRoomHoursPerMonth { get; set; }
    public int PrivateOfficeHoursPerMonth { get; set; }
    public int DeskCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
