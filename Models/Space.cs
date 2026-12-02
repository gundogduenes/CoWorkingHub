using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

public class Space
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid VenueId { get; set; }
    public Venue Venue { get; set; } = default!;
    public Guid? ZoneId { get; set; }
    public Zone? Zone { get; set; }
    public string Name { get; set; } = default!;
    public string? Description { get; set; }
    public List<string> PhotoUrls { get; set; } = new();
    public SpaceType Type { get; set; }
    public int Capacity { get; set; }
    public decimal HourlyPrice { get; set; }
    public decimal? MonthlyPrice { get; set; } // private offices only: they are rented by the month
    public CustomerAccess Access { get; set; } = CustomerAccess.Everyone;
    public int MinBookingHours { get; set; } = 1;
    public int? MaxBookingHours { get; set; } // null: no limit, only working hours apply
    public SpaceStatus Status { get; set; } = SpaceStatus.Active;
    public string? StatusNote { get; set; }
    public int PositionIndex { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
