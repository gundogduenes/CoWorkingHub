namespace CoWorkingHub.ViewModels.Bookings;

// A month count a private office can be rented for from the chosen start day
public class RentMonthOptionViewModel
{
    public int Months { get; set; }
    public DateOnly EndDate { get; set; }
    public decimal Price { get; set; }
}
