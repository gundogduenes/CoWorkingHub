using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

// A message sent from the contact page; the admin reads it in the panel
public class ContactMessage
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    // Set when the sender was signed in
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string Subject { get; set; } = string.Empty;
    public ContactUserType UserType { get; set; }
    public string Message { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadAt { get; set; }
}
