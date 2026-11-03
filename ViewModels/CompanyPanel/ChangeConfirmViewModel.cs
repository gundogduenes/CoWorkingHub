using CoWorkingHub.ViewModels.Bookings;
using CoWorkingHub.ViewModels.Catalog;

namespace CoWorkingHub.ViewModels.CompanyPanel;

public class ChangeConfirmViewModel
{
    public Guid SubscriptionId { get; set; }
    public Guid PackageId { get; set; }

    // Needed only when NeedsZone
    public Guid? ZoneId { get; set; }

    // Needed only for an upgrade
    public Guid? PaymentMethodId { get; set; }

    public bool AutoRenew { get; set; } = true;

    // Display only
    public string VenueName { get; set; } = string.Empty;
    public string CurrentPackageName { get; set; } = string.Empty;
    public CatalogPackageViewModel Package { get; set; } = new();
    public bool IsUpgrade { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal Credit { get; set; }
    public decimal AmountDue { get; set; }
    public bool NeedsZone { get; set; }
    public List<DeskZoneOptionViewModel> Zones { get; set; } = new();
    public List<CardOptionViewModel> Cards { get; set; } = new();
    public string? BlockedReason { get; set; }
}
