namespace CoWorkingHub.Models;

public class CheckIn
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid VenueId { get; set; }
    public Venue Venue { get; set; } = default!;
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;
    public Guid KioskDeviceId { get; set; }
    public KioskDevice KioskDevice { get; set; } = default!;

    // What the check-in is based on: either a booking or the company's subscription (allocated desk)
    public Guid? BookingId { get; set; }
    public Booking? Booking { get; set; }
    public Guid? SubscriptionId { get; set; }
    public Subscription? Subscription { get; set; }
    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }

    public DateTime CheckedInAt { get; set; } = DateTime.UtcNow;
    public DateTime? CheckedOutAt { get; set; }
    public bool AutoCheckedOut { get; set; }
    public DateTime? BreakStartedAt { get; set; }
    public int TotalBreakMinutes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public bool IsInside => CheckedOutAt is null && BreakStartedAt is null;
    public bool IsOnBreak => CheckedOutAt is null && BreakStartedAt is not null;
}
