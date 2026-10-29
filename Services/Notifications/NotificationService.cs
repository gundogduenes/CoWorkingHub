using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.ViewModels.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Notifications;

public class NotificationService(AppDbContext db) : INotificationService
{
    private const int PageSize = 50;

    public void Add(Guid userId, string title, string message)
    {
        db.Notifications.Add(new Notification { UserId = userId, Title = title, Message = message });
    }

    public Task<int> CountUnreadAsync(Guid userId)
    {
        return db.Notifications.CountAsync(n => n.UserId == userId && !n.IsRead);
    }

    public async Task<List<NotificationItemViewModel>> GetLatestAsync(Guid userId, int count)
    {
        var notifications = await db.Notifications
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.CreatedAt)
            .Take(count)
            .ToListAsync();

        return notifications.Select(n => new NotificationItemViewModel
        {
            Id = n.Id,
            Title = n.Title,
            Message = n.Message,
            IsRead = n.IsRead,
            CreatedAt = TurkeyTime.ToLocal(n.CreatedAt)
        }).ToList();
    }

    public async Task MarkAllReadAsync(Guid userId)
    {
        await db.Notifications
            .Where(n => n.UserId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
    }

    public async Task<NotificationsIndexViewModel> GetAndMarkReadAsync(Guid userId)
    {
        var items = await GetLatestAsync(userId, PageSize);
        await MarkAllReadAsync(userId);

        return new NotificationsIndexViewModel { Items = items };
    }
}
