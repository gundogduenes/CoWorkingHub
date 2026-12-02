namespace CoWorkingHub.ViewModels.VenuePanel;

// Id is null for spaces without a zone
public class DashboardZoneViewModel
{
    public Guid? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<DashboardSpaceViewModel> Spaces { get; set; } = new();
}
