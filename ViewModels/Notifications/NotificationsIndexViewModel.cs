namespace CoWorkingHub.ViewModels.Notifications;

public class NotificationsIndexViewModel
{
    public List<NotificationItemViewModel> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
