using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class KioskItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public KioskStatus Status { get; set; }
    public DateTime? PairedAt { get; set; }

    // UTC
    public DateTime? LastSeenAt { get; set; }

    public bool IsOnline { get; set; }
    public int CheckInsToday { get; set; }
}
