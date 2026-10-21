using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Models;

public class Payment
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public PaymentType Type { get; set; }
    public PaymentStatus Status { get; set; }
    public decimal Amount { get; set; }
    public decimal CommissionAmount { get; set; }

    public Guid? PaymentMethodId { get; set; }
    public PaymentMethod? PaymentMethod { get; set; }
    public Guid? PayerUserId { get; set; }
    public User? PayerUser { get; set; }
    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }
    public Guid VenueId { get; set; }
    public Venue Venue { get; set; } = default!;
    public Guid? BookingId { get; set; }
    public Booking? Booking { get; set; }
    public Guid? SubscriptionId { get; set; }
    public Subscription? Subscription { get; set; }

    // On refund records, points to the original payment
    public Guid? OriginalPaymentId { get; set; }
    public Payment? OriginalPayment { get; set; }

    public string? ProviderReference { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
