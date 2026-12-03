using CoWorkingHub.ViewModels.CheckIns;
using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.CheckIns;

// Entries and exits at a venue through its kiosks
public interface ICheckInService
{
    Task<CheckInPageViewModel> GetPageAsync(Guid userId);

    Task<ServiceResult> CheckInAsync(Guid userId, Guid kioskId);

    Task<ServiceResult> BreakAsync(Guid userId, Guid kioskId);

    Task<ServiceResult> BackAsync(Guid userId, Guid kioskId);

    // Not allowed during a break
    Task<ServiceResult> CheckOutAsync(Guid userId, Guid kioskId);

    Task<VenueCheckInsViewModel> GetVenueListAsync(Guid venueId, DateOnly? date, int page);

    // Staff checks a customer in with the code on the kiosk screen
    Task<ServiceResult> ManualCheckInAsync(Guid venueId, Guid staffUserId, ManualCheckInViewModel model);

    Task<ServiceResult> StaffCheckOutAsync(Guid venueId, Guid staffUserId, Guid checkInId);

    Task<int> GetInsideCountAsync(Guid venueId);

    // Bookings that ended and venues that closed
    Task AutoCheckOutAsync();
}
