namespace CoWorkingHub.ViewModels.VenuePanel;

public class KiosksIndexViewModel
{
    public List<KioskItemViewModel> Items { get; set; } = new();

    // Shown once, right after a code is made
    public string? PairingCode { get; set; }
    public Guid? PairingKioskId { get; set; }
    public string? PairingDeviceName { get; set; }
    public DateTime? PairingExpiresAt { get; set; }
}
