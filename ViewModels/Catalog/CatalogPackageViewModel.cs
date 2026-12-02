namespace CoWorkingHub.ViewModels.Catalog;

public class CatalogPackageViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string Color { get; set; } = string.Empty;
    public int MeetingRoomHoursPerMonth { get; set; }
    public int PrivateOfficeCount { get; set; }
    public int DeskCount { get; set; }

    // Month options, shortest first
    public List<PackagePriceOptionViewModel> Prices { get; set; } = new();
}
