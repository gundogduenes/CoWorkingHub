namespace CoWorkingHub.Services.Payments;

// Result of saving a card at the payment provider
public record CardTokenResult(bool Succeeded, string? Token, string? Brand, string? Last4, string? Error)
{
    public static CardTokenResult Fail(string error) => new(false, null, null, null, error);
}
