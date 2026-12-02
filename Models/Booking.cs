using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

public class Booking
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid SpaceId { get; set; }
    public Space Space { get; set; } = default!;
    public Guid VenueId { get; set; }
    public Venue Venue { get; set; } = default!;
    public Guid UserId { get; set; }
    public User User { get; set; } = default!;
    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid? SubscriptionId { get; set; }
    public Subscription? Subscription { get; set; }

    public DateTime StartAt { get; set; }
    public DateTime EndAt { get; set; }
    public BookingStatus Status { get; set; } = BookingStatus.Confirmed;

    // Pricing details are copied at booking time (snapshot)
    public decimal HourlyPrice { get; set; }
    public int TotalHours { get; set; }

    // Private office rental: the number of months and the monthly price; null for hourly bookings
    public int? RentalMonths { get; set; }
    public decimal? MonthlyPrice { get; set; }
    public int CoveredHours { get; set; }
    public decimal ChargedAmount { get; set; }
    public Guid? PaymentMethodId { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public bool PaidByCompany { get; set; }
    public decimal CommissionRate { get; set; }
    public decimal CommissionAmount { get; set; }

    public decimal RefundedAmount { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string? CancelReason { get; set; }
    public DateTime? ReminderSentAt { get; set; }
    public Guid? TransferredFromSpaceId { get; set; }
    public Space? TransferredFromSpace { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
