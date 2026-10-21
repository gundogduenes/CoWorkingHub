using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

public class Subscription
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid CompanyId { get; set; }
    public Company Company { get; set; } = default!;
    public Guid VenueId { get; set; }
    public Venue Venue { get; set; } = default!;
    public Guid PackageId { get; set; }
    public Package Package { get; set; } = default!;
    public Guid? PreviousSubscriptionId { get; set; }
    public Subscription? PreviousSubscription { get; set; }

    // Values copied from the package at purchase time (snapshot)
    public string PackageName { get; set; } = default!;
    public int DurationMonths { get; set; }
    public decimal Price { get; set; }
    public decimal CommissionRate { get; set; }
    public int MeetingRoomHoursPerMonth { get; set; }
    public int PrivateOfficeHoursPerMonth { get; set; }
    public int DeskCount { get; set; }

    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public bool AutoRenew { get; set; }
    public SubscriptionStatus Status { get; set; } = SubscriptionStatus.Active;
    public DateOnly? GraceUntil { get; set; }
    public DateTime? RenewalReminderSentAt { get; set; }
    public bool Renewed { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<DeskAllocation> DeskAllocations { get; set; } = new List<DeskAllocation>();
}
