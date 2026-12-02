namespace CoWorkingHub.ViewModels.Catalog;

public class CatalogZoneViewModel
{
    // null = spaces without a zone, shown last
    public Guid? Id { get; set; }
    public string? Name { get; set; }

    // Desks are shown as pools, other spaces one by one
    public List<CatalogDeskPoolViewModel> DeskPools { get; set; } = new();
    public List<CatalogSpaceViewModel> Spaces { get; set; } = new();
}
