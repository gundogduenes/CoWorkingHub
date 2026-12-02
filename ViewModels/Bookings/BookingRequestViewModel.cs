using System.ComponentModel.DataAnnotations;
using CoWorkingHub.ViewModels.PaymentMethods;

namespace CoWorkingHub.ViewModels.Bookings;

// Posted by the booking form; the date and hours are in the venue's time
public class BookingRequestViewModel
{
    public Guid SpaceId { get; set; }

    public DateOnly Date { get; set; }

    // Not used for a private office rental
    [Range(0, 23, ErrorMessage = "Please choose a start time.")]
    public int? StartHour { get; set; }

    [Range(1, 24, ErrorMessage = "Please choose how many hours.")]
    public int Hours { get; set; } = 1;

    // Private office rental only
    [Range(1, 12, ErrorMessage = "Please choose how many months.")]
    public int Months { get; set; } = 1;

    // Card fields are not used when the company pays
    public bool PayWithCompany { get; set; }

    // Empty when paying with a new card
    public Guid? PaymentMethodId { get; set; }

    public AddCardViewModel? NewCard { get; set; }

    public bool SaveCard { get; set; }
}
