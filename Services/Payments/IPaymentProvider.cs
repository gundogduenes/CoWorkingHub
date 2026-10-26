namespace CoWorkingHub.Services.Payments;

// Payment provider (like iyzico or Stripe). Card numbers never reach the database.
public interface IPaymentProvider
{
    Task<CardTokenResult> TokenizeAsync(string cardNumber, int expMonth, int expYear, string cvc);

    Task<ProviderResult> ChargeAsync(string token, decimal amount);

    Task<ProviderResult> RefundAsync(string reference, decimal amount);
}
