using CoWorkingHub.Data;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Bookings;

// Every 10 minutes: reminds customers about 1 hour before their booking starts
public class BookingReminderWorker(IServiceScopeFactory scopeFactory, ILogger<BookingReminderWorker> logger)
    : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(10);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval);
        do
        {
            try
            {
                await SendRemindersAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Sending booking reminders failed.");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task SendRemindersAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var notificationService = scope.ServiceProvider.GetRequiredService<INotificationService>();
        var bookingEmailService = scope.ServiceProvider.GetRequiredService<IBookingEmailService>();

        var now = DateTime.UtcNow;
        var until = now.AddHours(1);

        // Bookings made less than an hour before the start get no reminder
        var bookings = await db.Bookings
            .Include(b => b.Space)
            .Include(b => b.Venue)
            .Where(b => b.Status == BookingStatus.Confirmed && b.ReminderSentAt == null
                && b.StartAt > now && b.StartAt <= until && b.CreatedAt < b.StartAt.AddHours(-1))
            .ToListAsync(cancellationToken);

        foreach (var booking in bookings)
        {
            var start = TurkeyTime.ToLocal(booking.StartAt);
            notificationService.Add(booking.UserId, "Booking reminder",
                $"{booking.Space.Name} at {booking.Venue.Name} starts at {start:HH:mm}.");
            booking.ReminderSentAt = now;
        }

        if (bookings.Count > 0)
        {
            await db.SaveChangesAsync(cancellationToken);
        }

        // Emails after saving, so a failed save doesn't send them twice
        foreach (var booking in bookings)
        {
            await bookingEmailService.SendReminderAsync(booking.Id);
        }
    }
}
