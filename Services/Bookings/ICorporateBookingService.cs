using CoWorkingHub.Models;

namespace CoWorkingHub.Services.Bookings;

// Paying for bookings with a company subscription
public interface ICorporateBookingService
{
    // Null if the user's company can't pay for this space on that day
    Task<CompanyPaymentOption?> GetOptionAsync(Guid userId, Space space, DateOnly day);

    // True if the user is in a company subscribed at the venue on that day
    Task<bool> CanBookCorporateOnlyAsync(Guid userId, Guid venueId, DateOnly day);

    // Company-paid amount of the member this month, minus refunds
    Task<decimal> GetMonthSpendingAsync(Guid userId, Guid companyId);
}
