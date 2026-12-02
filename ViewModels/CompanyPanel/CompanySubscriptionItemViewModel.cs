using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.CompanyPanel;

public class CompanySubscriptionItemViewModel
{
    public Guid Id { get; set; }
    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int DurationMonths { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public SubscriptionStatus Status { get; set; }
    public DateOnly? GraceUntil { get; set; }
    public bool CanChangePackage { get; set; }
    public bool CanCancelScheduled { get; set; }
    public bool AutoRenew { get; set; }
    public int MeetingRoomHoursPerMonth { get; set; }
    public int PrivateOfficeCount { get; set; }
    public int DeskCount { get; set; }

    // This subscription month
    public int MeetingRoomHoursUsed { get; set; }

    // "Zone - Desk"
    public List<string> Desks { get; set; } = new();

    // Names of the reserved private offices
    public List<string> Offices { get; set; } = new();
}
