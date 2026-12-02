using CoWorkingHub.ViewModels.Contact;

namespace CoWorkingHub.Services.Contact;

public interface IContactService
{
    // Saves the message and emails the support address
    Task SendAsync(ContactViewModel model, Guid? userId);

    Task<AdminContactIndexViewModel> GetAdminListAsync(bool unreadOnly, string? query, int page);

    // For the badge in the admin menu
    Task<int> GetUnreadCountAsync();

    // Opening a message marks it read
    Task<ContactMessageDetailsViewModel?> OpenAsync(Guid id);

    Task<ServiceResult> MarkUnreadAsync(Guid id);
}
