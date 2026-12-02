using CoWorkingHub.Models;
using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Kiosks;

// Kiosk tablets of a venue: pairing and the rotating code
public interface IKioskService
{
    Task<KiosksIndexViewModel> GetIndexAsync(Guid venueId);

    // Code is the 6-digit pairing code, shown once
    Task<(ServiceResult Result, string? Code, Guid? KioskId)> CreateAsync(Guid venueId, AddKioskViewModel model);

    Task<(ServiceResult Result, string? Code, string? Name)> NewCodeAsync(Guid venueId, Guid kioskId);

    Task<ServiceResult> RevokeAsync(Guid venueId, Guid kioskId);

    // Returns the cookie value for the tablet, or null if the code is wrong
    Task<string?> PairAsync(string code);

    // The paired tablet of the cookie, or null
    Task<KioskDevice?> FindByCookieAsync(string? cookie);

    // A paired kiosk, without checking the code
    Task<KioskDevice?> FindActiveAsync(Guid kioskId);

    // The kiosk if the code is its current one
    Task<KioskDevice?> FindByCodeAsync(Guid kioskId, string? code);

    // For a code typed by hand; venueId limits it to one venue's kiosks
    Task<KioskDevice?> FindByManualCodeAsync(string? code, Guid? venueId = null);
}
