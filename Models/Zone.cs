namespace CoWorkingHub.Models;

public class Zone
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid VenueId { get; set; }
    public Venue Venue { get; set; } = default!;
    public string Name { get; set; } = default!;
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<Space> Spaces { get; set; } = new List<Space>();
}
