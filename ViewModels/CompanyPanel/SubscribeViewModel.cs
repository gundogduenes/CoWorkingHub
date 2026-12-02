using CoWorkingHub.ViewModels.Bookings;
using CoWorkingHub.ViewModels.Catalog;
using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.ViewModels.CompanyPanel;

public class SubscribeViewModel
{
    public Guid PackageId { get; set; }
    public int Months { get; set; }

    // Needed only when the package has desks
    public Guid? ZoneId { get; set; }

    public Guid? PaymentMethodId { get; set; }

    public bool AutoRenew { get; set; } = true;

    // Chosen private offices; needed only when the package has offices
    public List<Guid> OfficeIds { get; set; } = new();

    // Display only
    public CatalogPackageViewModel Package { get; set; } = new();
    public PackagePriceOptionViewModel Selected { get; set; } = new();
    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public List<DeskZoneOptionViewModel> Zones { get; set; } = new();
    public List<SpaceOptionViewModel> Offices { get; set; } = new();
    public List<CardOptionViewModel> Cards { get; set; } = new();
    public string? BlockedReason { get; set; }
}
