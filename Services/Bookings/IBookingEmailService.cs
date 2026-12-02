namespace CoWorkingHub.Services.Bookings;

// Booking emails to the customer: confirmation, reminder and cancellation
public interface IBookingEmailService
{
    Task SendConfirmedAsync(Guid bookingId);

    Task SendReminderAsync(Guid bookingId);

    // reason: shown in the email (venue cancellation, ended subscription), null for the customer's own cancel
    Task SendCancelledAsync(Guid bookingId, string? reason);
}
