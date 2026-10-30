namespace CoWorkingHub.ViewModels.Catalog;

public class CatalogPackageViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DurationMonths { get; set; }
    public decimal Price { get; set; }
    public string Color { get; set; } = string.Empty;
    public int MeetingRoomHoursPerMonth { get; set; }
    public int PrivateOfficeHoursPerMonth { get; set; }
    public int DeskCount { get; set; }
}
