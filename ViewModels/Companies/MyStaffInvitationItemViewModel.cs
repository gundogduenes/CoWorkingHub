namespace CoWorkingHub.ViewModels.Companies;

public class MyStaffInvitationItemViewModel
{
    public Guid Id { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string VenueCity { get; set; } = string.Empty;
    public string InvitedByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime ExpiresAt { get; set; }
}
