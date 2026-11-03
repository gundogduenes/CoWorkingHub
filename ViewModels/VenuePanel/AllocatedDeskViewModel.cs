namespace CoWorkingHub.ViewModels.VenuePanel;

public class AllocatedDeskViewModel
{
    public Guid AllocationId { get; set; }
    public Guid SpaceId { get; set; }
    public string SpaceName { get; set; } = string.Empty;
    public string? ZoneName { get; set; }
}
