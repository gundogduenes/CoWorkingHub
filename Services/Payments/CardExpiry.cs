namespace CoWorkingHub.Services.Payments;

public static class CardExpiry
{
    // A card can be used until the end of its expiry month
    public static bool IsExpired(int expMonth, int expYear)
    {
        var now = DateTime.UtcNow;
        return expYear < now.Year || (expYear == now.Year && expMonth < now.Month);
    }

    // MM/YY
    public static (int Month, int Year) Parse(string expiry)
    {
        var parts = expiry.Replace(" ", "").Split('/');
        return (int.Parse(parts[0]), 2000 + int.Parse(parts[1]));
    }
}
