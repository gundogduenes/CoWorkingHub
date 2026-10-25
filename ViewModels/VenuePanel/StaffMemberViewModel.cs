using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class StaffMemberViewModel
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public VenueStaffRole Role { get; set; }
    public DateTime CreatedAt { get; set; }
    public bool IsMe { get; set; }
}
