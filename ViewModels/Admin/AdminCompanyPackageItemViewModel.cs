using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Admin;

public class AdminCompanyPackageItemViewModel
{
    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string PackageName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public SubscriptionStatus Status { get; set; }
}
