namespace CoWorkingHub.ViewModels.Admin;

public class AmenityListItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Icon { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public int VenueCount { get; set; }
}
