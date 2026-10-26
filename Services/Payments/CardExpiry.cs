namespace CoWorkingHub.Services.Payments;

public static class CardExpiry
{
    // A card can be used until the end of its expiry month
    public static bool IsExpired(int expMonth, int expYear)
    {
        var now = DateTime.UtcNow;
        return expYear < now.Year || (expYear == now.Year && expMonth < now.Month);
    }
}
