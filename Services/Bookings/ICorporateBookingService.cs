using CoWorkingHub.Models;

namespace CoWorkingHub.Services.Bookings;

// Paying for bookings with a company subscription
public interface ICorporateBookingService
{
    // Null if the user's company can't pay for this space on that day
    Task<CompanyPaymentOption?> GetOptionAsync(Guid userId, Space space, DateOnly day);

    // Company card and limit for renting a private office; null if the user is not in a company
    Task<CompanyPaymentOption?> GetRentOptionAsync(Guid userId);

    // True if the user is in a company subscribed at the venue on that day
    Task<bool> CanBookCorporateOnlyAsync(Guid userId, Guid venueId, DateOnly day);
}
