namespace CoWorkingHub.Models;

public class PlatformSetting
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public decimal BookingCommissionRate { get; set; }
    public decimal SubscriptionCommissionRate { get; set; }
}
