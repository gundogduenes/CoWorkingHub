using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Services.Email;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Bookings;

public class BookingEmailService(AppDbContext db, IEmailSender emailSender, ILinkService linkService) : IBookingEmailService
{
    public async Task SendConfirmedAsync(Guid bookingId)
    {
        var booking = await FindAsync(bookingId);
        if (booking is null)
        {
            return;
        }

        var start = TurkeyTime.ToLocal(booking.StartAt);
        var end = TurkeyTime.ToLocal(booking.EndAt);
        var link = linkService.Action("Details", "Bookings", new { id = booking.Id });
        var body = EmailTemplates.BookingConfirmed(booking.User.FirstName, booking.Venue.Name, booking.Space.Name,
            Address(booking.Venue), start, end, PaymentText(booking), link);

        await emailSender.SendAsync(booking.User.Email, $"Booking confirmed: {booking.Venue.Name}", body);
    }

    public async Task SendReminderAsync(Guid bookingId)
    {
        var booking = await FindAsync(bookingId);
        if (booking is null)
        {
            return;
        }

        var start = TurkeyTime.ToLocal(booking.StartAt);
        var end = TurkeyTime.ToLocal(booking.EndAt);
        var link = linkService.Action("Details", "Bookings", new { id = booking.Id });
        var body = EmailTemplates.BookingReminder(booking.User.FirstName, booking.Venue.Name, booking.Space.Name,
            Address(booking.Venue), start, end, link);

        await emailSender.SendAsync(booking.User.Email, $"Reminder: your booking at {booking.Venue.Name} starts at {start:HH:mm}", body);
    }

    public async Task SendCancelledAsync(Guid bookingId, string? reason)
    {
        var booking = await FindAsync(bookingId);
        if (booking is null)
        {
            return;
        }

        var start = TurkeyTime.ToLocal(booking.StartAt);
        var end = TurkeyTime.ToLocal(booking.EndAt);
        var link = linkService.Action("Index", "Venues");
        var body = EmailTemplates.BookingCancelled(booking.User.FirstName, booking.Venue.Name, booking.Space.Name,
            start, end, RefundText(booking), reason, link);

        await emailSender.SendAsync(booking.User.Email, $"Booking cancelled: {booking.Venue.Name}", body);
    }

    private Task<Booking?> FindAsync(Guid bookingId)
    {
        return db.Bookings
            .Include(b => b.User)
            .Include(b => b.Venue)
            .Include(b => b.Space)
            .Include(b => b.PaymentMethod)
            .Include(b => b.Company)
            .FirstOrDefaultAsync(b => b.Id == bookingId);
    }

    private static string Address(Venue venue)
    {
        return $"{venue.Address}, {venue.District}/{venue.City}";
    }

    // For example "₺450.00 · Visa •••• 4242" or "6 package hours · Acme"
    private static string PaymentText(Booking booking)
    {
        var parts = new List<string>();
        if (booking.CoveredHours > 0)
        {
            parts.Add($"{booking.CoveredHours} package hours · {booking.Company?.Name}");
        }

        if (booking.ChargedAmount > 0)
        {
            var card = booking.PaymentMethod is null ? "" : $" · {booking.PaymentMethod.Brand} •••• {booking.PaymentMethod.Last4}";
            parts.Add($"₺{booking.ChargedAmount:N2}{card}");
        }

        return parts.Count == 0 ? "Free" : string.Join(" + ", parts);
    }

    // null when nothing comes back
    private static string? RefundText(Booking booking)
    {
        var parts = new List<string>();
        if (booking.RefundedAmount > 0)
        {
            parts.Add($"₺{booking.RefundedAmount:N2}");
        }

        if (booking.CoveredHours > 0)
        {
            parts.Add($"{booking.CoveredHours} package hours");
        }

        return parts.Count == 0 ? null : string.Join(" + ", parts);
    }
}
