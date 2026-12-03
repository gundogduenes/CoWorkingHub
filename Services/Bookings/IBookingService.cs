using CoWorkingHub.ViewModels.Bookings;

namespace CoWorkingHub.Services.Bookings;

// Bookings of customers on the site
public interface IBookingService
{
    // Null if the space can't be booked
    Task<BookingFormViewModel?> GetFormAsync(Guid userId, Guid spaceId, DateOnly? date);

    // Returns the new booking's id
    Task<(ServiceResult Result, Guid? BookingId)> CreateAsync(Guid userId, BookingRequestViewModel model);

    Task<MyBookingsViewModel> GetMineAsync(Guid userId, string? tab, int page);

    Task<BookingDetailsViewModel?> GetDetailsAsync(Guid userId, Guid bookingId);

    Task<ServiceResult> CancelAsync(Guid userId, Guid bookingId);

    // Cancel by the venue manager; always a full refund
    Task<ServiceResult> CancelByVenueAsync(Guid venueId, Guid bookingId, string reason);

    // When an account is deleted; always a full refund
    Task CancelUpcomingForDeletedUserAsync(Guid userId);

    // When a company subscription expires; always a full refund
    Task CancelUpcomingForSubscriptionAsync(Guid subscriptionId);
}
