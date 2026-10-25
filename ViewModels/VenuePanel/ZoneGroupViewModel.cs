namespace CoWorkingHub.ViewModels.VenuePanel;

public class ZoneGroupViewModel
{
    // Null for spaces without a zone
    public Guid? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<SpaceListItemViewModel> Spaces { get; set; } = new();
}
