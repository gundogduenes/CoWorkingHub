using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

public class KioskDevice
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid VenueId { get; set; }
    public Venue Venue { get; set; } = default!;
    public string Name { get; set; } = default!;
    public KioskStatus Status { get; set; } = KioskStatus.PendingPairing;

    // Only the hashes of the code and key are stored, not the values themselves
    public string? PairingCodeHash { get; set; }
    public DateTime? PairingCodeExpiresAt { get; set; }
    public string? DeviceKeyHash { get; set; }
    public DateTime? PairedAt { get; set; }
    public DateTime? LastSeenAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
