using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.ViewModels.Notifications;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Notifications;

public class NotificationService(AppDbContext db) : INotificationService
{
    private const int PageSize = 20;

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

    public async Task<NotificationsIndexViewModel> GetAndMarkReadAsync(Guid userId, int page)
    {
        var mine = db.Notifications.Where(n => n.UserId == userId);
        var totalCount = await mine.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var notifications = await mine
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();
        await MarkAllReadAsync(userId);

        return new NotificationsIndexViewModel
        {
            Items = notifications.Select(n => new NotificationItemViewModel
            {
                Id = n.Id,
                Title = n.Title,
                Message = n.Message,
                IsRead = n.IsRead,
                CreatedAt = TurkeyTime.ToLocal(n.CreatedAt)
            }).ToList(),
            Page = page,
            TotalPages = totalPages
        };
    }
}
