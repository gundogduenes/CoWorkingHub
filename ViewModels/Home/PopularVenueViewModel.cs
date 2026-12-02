namespace CoWorkingHub.ViewModels.Home;

public class PopularVenueViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public List<string> PhotoUrls { get; set; } = new();

    // e.g. "08:00 - 22:00" or "Open 24 hours"; null when closed today
    public string? TodayHours { get; set; }

    public int DeskCount { get; set; }
    public int MeetingRoomCount { get; set; }
    public int PrivateOfficeCount { get; set; }
    public List<string> Amenities { get; set; } = new();
}
