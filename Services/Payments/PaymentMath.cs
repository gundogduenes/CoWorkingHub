namespace CoWorkingHub.Services.Payments;

// Money math shared by bookings and subscriptions; amounts are rounded to kuruş
public static class PaymentMath
{
    // Part of an amount by a percent, e.g. the platform commission or a late-cancel refund
    public static decimal Percent(decimal amount, decimal percent)
    {
        return Math.Round(amount * percent / 100m, 2);
    }

    // Platform commission for a charged amount
    public static decimal Commission(decimal amount, decimal commissionRate)
    {
        return Percent(amount, commissionRate);
    }

    // The same share of a value as part is of whole, e.g. commission returned with a partial refund
    public static decimal Share(decimal value, decimal part, decimal whole)
    {
        return whole == 0 ? 0 : Math.Round(value * part / whole, 2);
    }
}
