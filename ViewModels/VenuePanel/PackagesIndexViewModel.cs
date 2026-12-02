namespace CoWorkingHub.ViewModels.VenuePanel;

public class PackagesIndexViewModel
{
    // Active packages first
    public List<PackageListItemViewModel> Items { get; set; } = new();

    // Package form in the drawer; null = closed
    public PackageFormViewModel? Form { get; set; }
}
