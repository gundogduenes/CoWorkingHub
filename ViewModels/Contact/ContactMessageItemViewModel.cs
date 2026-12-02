namespace CoWorkingHub.ViewModels.Contact;

// One row of the admin message list
public class ContactMessageItemViewModel
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    // First 120 characters of the message
    public string Preview { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public bool IsRead { get; set; }
}
