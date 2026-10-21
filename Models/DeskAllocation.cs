namespace CoWorkingHub.Models;

public class DeskAllocation
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid SubscriptionId { get; set; }
    public Subscription Subscription { get; set; } = default!;
    public Guid SpaceId { get; set; }
    public Space Space { get; set; } = default!;
    public DateOnly StartDate { get; set; }
    public DateOnly EndDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
