using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class VenueSubscriptionItemViewModel
{
    public Guid Id { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public SubscriptionStatus Status { get; set; }
    public bool AutoRenew { get; set; }
    public int MeetingRoomHoursPerMonth { get; set; }
    public int PrivateOfficeCount { get; set; }

    // Meeting room hours of this subscription month; null when the package has none
    public int? RoomHoursTotal { get; set; }
    public int RoomHoursUsed { get; set; }

    public int DeskCount { get; set; }
    public List<AllocatedDeskViewModel> Desks { get; set; } = new();
}
