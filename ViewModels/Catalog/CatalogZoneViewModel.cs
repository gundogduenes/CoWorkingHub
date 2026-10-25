namespace CoWorkingHub.ViewModels.Catalog;

public class CatalogZoneViewModel
{
    // null = spaces without a zone, shown last
    public string? Name { get; set; }

    public List<CatalogSpaceViewModel> Spaces { get; set; } = new();
}
