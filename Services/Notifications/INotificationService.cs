using CoWorkingHub.ViewModels.Notifications;

namespace CoWorkingHub.Services.Notifications;

// In-app notifications
public interface INotificationService
{
    // Added to the context; saved with the caller's SaveChanges
    void Add(Guid userId, string title, string message);

    Task<int> CountUnreadAsync(Guid userId);

    // Latest notifications, without marking them as read
    Task<List<NotificationItemViewModel>> GetLatestAsync(Guid userId, int count);

    Task MarkAllReadAsync(Guid userId);

    // Latest notifications; marks them as read
    Task<NotificationsIndexViewModel> GetAndMarkReadAsync(Guid userId, int page);
}
