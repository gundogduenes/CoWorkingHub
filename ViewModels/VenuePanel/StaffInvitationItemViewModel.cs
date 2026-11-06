namespace CoWorkingHub.ViewModels.VenuePanel;

public class StaffInvitationItemViewModel
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string InvitedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}
