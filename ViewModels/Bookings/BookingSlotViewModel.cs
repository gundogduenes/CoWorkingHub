namespace CoWorkingHub.ViewModels.Bookings;

// One opening hour of the chosen day
public class BookingSlotViewModel
{
    public int Hour { get; set; }

    public bool IsAvailable { get; set; }
}
