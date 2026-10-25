using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Admin;

public class VenueStaffItemViewModel
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public VenueStaffRole Role { get; set; }
    public DateTime CreatedAt { get; set; }
}
