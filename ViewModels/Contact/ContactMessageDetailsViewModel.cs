using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Contact;

public class ContactMessageDetailsViewModel
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Subject { get; set; } = string.Empty;
    public ContactUserType UserType { get; set; }
    public string Message { get; set; } = string.Empty;
    // The sender was signed in with this account
    public bool HasAccount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ReadAt { get; set; }
}
