using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.PaymentMethods;

namespace CoWorkingHub.ViewModels.Bookings;

public class BookingFormViewModel
{
    public Guid SpaceId { get; set; }
    public string SpaceName { get; set; } = string.Empty;
    public SpaceType SpaceType { get; set; }
    public int Capacity { get; set; }
    public decimal HourlyPrice { get; set; }
    public int MinBookingHours { get; set; }
    public int? MaxBookingHours { get; set; }

    // Private offices are rented by the month from the chosen day
    public decimal MonthlyPrice { get; set; }
    public List<RentMonthOptionViewModel> MonthOptions { get; set; } = new();

    // Desks are booked from a pool; the system picks a free desk on booking
    public bool IsDeskPool { get; set; }
    public string FirstDeskName { get; set; } = string.Empty;
    public string LastDeskName { get; set; } = string.Empty;
    public int DeskCount { get; set; }

    public Guid VenueId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string? CoverPhotoUrl { get; set; }
    public int FreeCancellationHours { get; set; }
    public int LateCancellationRefundPercent { get; set; }

    public DateOnly Date { get; set; }
    public DateOnly MinDate { get; set; }
    public DateOnly MaxDate { get; set; }
    public List<DayOfWeek> ClosedDays { get; set; } = new();

    public bool IsOpen { get; set; }
    public List<BookingSlotViewModel> Slots { get; set; } = new();

    // Valid cards only
    public List<CardOptionViewModel> Cards { get; set; } = new();

    // Null if the user's company can't pay here
    public CompanyPaymentViewModel? Company { get; set; }

    // Set when the user can't book here; the form is hidden
    public string? BlockedReason { get; set; }

    // Values sent back after a failed post
    public int? StartHour { get; set; }
    public int Hours { get; set; } = 1;
    public int Months { get; set; } = 1;
    public bool PayWithCompany { get; set; }
    public Guid? PaymentMethodId { get; set; }
    public AddCardViewModel? NewCard { get; set; }
    public bool SaveCard { get; set; }
}
