namespace CoWorkingHub.Services.Payments;

// Result of a charge or refund; Reference is the provider's transaction id
public record ProviderResult(bool Succeeded, string? Reference, string? Error)
{
    public static ProviderResult Fail(string error) => new(false, null, error);
}
