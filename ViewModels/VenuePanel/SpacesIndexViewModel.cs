namespace CoWorkingHub.ViewModels.VenuePanel;

public class SpacesIndexViewModel
{
    public bool IsManager { get; set; }
    public List<ZoneGroupViewModel> Zones { get; set; } = new();
}
