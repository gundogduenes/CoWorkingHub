namespace CoWorkingHub.ViewModels.PaymentMethods;

public class PaymentMethodsIndexViewModel
{
    // Default card first, then the newest
    public List<PaymentCardViewModel> Cards { get; set; } = new();

    public int MaxCards { get; set; }

    public bool CanAddCard => Cards.Count < MaxCards;
}
