using CoWorkingHub.ViewModels.Bookings;
using CoWorkingHub.ViewModels.Catalog;

namespace CoWorkingHub.ViewModels.CompanyPanel;

public class SubscribeViewModel
{
    public Guid PackageId { get; set; }

    // Needed only when the package has desks
    public Guid? ZoneId { get; set; }

    public Guid? PaymentMethodId { get; set; }

    public bool AutoRenew { get; set; } = true;

    // Display only
    public CatalogPackageViewModel Package { get; set; } = new();
    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public List<DeskZoneOptionViewModel> Zones { get; set; } = new();
    public List<CardOptionViewModel> Cards { get; set; } = new();
    public string? BlockedReason { get; set; }
}
