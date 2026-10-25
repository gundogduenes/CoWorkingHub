using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Admin;

public class AdminVenueListItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public VenueStatus Status { get; set; }
    public bool IsPublished { get; set; }
    public int SpaceCount { get; set; }
    public List<string> ManagerNames { get; set; } = new();
    public DateTime CreatedAt { get; set; }
}
