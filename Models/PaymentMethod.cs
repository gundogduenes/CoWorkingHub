namespace CoWorkingHub.Models;

public class PaymentMethod
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    // A card belongs to either a user or a company, not both
    public Guid? UserId { get; set; }
    public User? User { get; set; }
    public Guid? CompanyId { get; set; }
    public Company? Company { get; set; }

    // The card number and CVV are not stored, only the payment provider's token
    public string ProviderToken { get; set; } = default!;
    public string Brand { get; set; } = default!;
    public string Last4 { get; set; } = default!;
    public int ExpMonth { get; set; }
    public int ExpYear { get; set; }
    public string HolderName { get; set; } = default!;
    public bool IsDefault { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
