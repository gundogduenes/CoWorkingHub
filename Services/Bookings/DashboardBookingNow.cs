namespace CoWorkingHub.Services.Bookings;

// A booking that is happening right now, for the dashboard
public class DashboardBookingNow
{
    public Guid SpaceId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
}
