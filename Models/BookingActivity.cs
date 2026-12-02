using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

// One step of a booking: check-in, break, check-out or a move to another space
public class BookingActivity
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid BookingId { get; set; }
    public Booking Booking { get; set; } = default!;
    public BookingActivityType Type { get; set; }

    // The kiosk used, or the staff member who did it
    public Guid? KioskDeviceId { get; set; }
    public KioskDevice? KioskDevice { get; set; }
    public Guid? StaffUserId { get; set; }
    public User? StaffUser { get; set; }

    // For example "Desk 101 → Desk 104"
    public string? Note { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
