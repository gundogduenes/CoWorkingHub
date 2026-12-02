namespace CoWorkingHub.ViewModels.Catalog;

// The signed-in company admin's subscription at the venue page's venue
public class VenueCompanySubscriptionViewModel
{
    public Guid SubscriptionId { get; set; }
    public Guid PackageId { get; set; }
    public int Months { get; set; }
    public string PackageName { get; set; } = string.Empty;
    public int DeskCount { get; set; }
    public DateOnly EndDate { get; set; }
    public bool AutoRenew { get; set; }
    public bool CanChangePackage { get; set; }

    // Package change waiting after this one
    public Guid? ScheduledPackageId { get; set; }
    public int? ScheduledMonths { get; set; }
    public DateOnly? ScheduledStartDate { get; set; }
}
