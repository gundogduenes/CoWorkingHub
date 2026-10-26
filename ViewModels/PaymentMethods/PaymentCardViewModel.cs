namespace CoWorkingHub.ViewModels.PaymentMethods;

public class PaymentCardViewModel
{
    public Guid Id { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Last4 { get; set; } = string.Empty;
    public int ExpMonth { get; set; }
    public int ExpYear { get; set; }
    public string HolderName { get; set; } = string.Empty;
    public bool IsDefault { get; set; }
    public bool IsExpired { get; set; }
}
