namespace CoWorkingHub.ViewModels.VenuePanel;

public class SpacesIndexViewModel
{
    public bool IsManager { get; set; }
    public List<ZoneGroupViewModel> Zones { get; set; } = new();

    // Open zone tab; both empty = first tab
    public Guid? ActiveZoneId { get; set; }
    public bool ActiveNoZone { get; set; }

    // Space form in the drawer; null = closed
    public SpaceFormViewModel? Form { get; set; }
}
