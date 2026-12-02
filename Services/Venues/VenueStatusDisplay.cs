using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Services.Venues;

// One label and style per venue status, used by every badge and banner.
// A venue that was never published shows "Setting up" instead of "Offline".
public static class VenueStatusDisplay
{
    public static string Text(VenueStatus status, bool isPublished) => status switch
    {
        VenueStatus.Active => "Live",
        VenueStatus.Suspended => "Suspended",
        _ when !isPublished => "Setting up",
        _ => "Offline"
    };

    public static string BadgeClass(VenueStatus status, bool isPublished) => status switch
    {
        VenueStatus.Active => "bg-success-subtle text-success-emphasis",
        VenueStatus.Suspended => "bg-danger-subtle text-danger-emphasis",
        _ when !isPublished => "bg-warning-subtle text-warning-emphasis",
        _ => "bg-secondary-subtle text-secondary-emphasis"
    };

    // Extra classes for the venue-banner card
    public static string BannerClass(VenueStatus status) => status switch
    {
        VenueStatus.Active => "",
        VenueStatus.Suspended => " is-offline is-suspended",
        _ => " is-offline"
    };
}
