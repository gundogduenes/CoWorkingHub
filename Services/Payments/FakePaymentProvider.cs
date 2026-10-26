namespace CoWorkingHub.Services.Payments;

// Test provider: checks cards like a real one but moves no money.
// 4000 0000 0000 0002 is always declined, 4000 0000 0000 9995 has insufficient funds.
public class FakePaymentProvider : IPaymentProvider
{
    private const string DeclinedCard = "4000000000000002";
    private const string NoFundsCard = "4000000000009995";

    public Task<CardTokenResult> TokenizeAsync(string cardNumber, int expMonth, int expYear, string cvc)
    {
        var digits = new string(cardNumber.Where(char.IsDigit).ToArray());
        var brand = GetBrand(digits);

        if (brand is null)
        {
            return Task.FromResult(CardTokenResult.Fail("This card type is not supported."));
        }

        if (digits.Length != 16 || !PassesLuhn(digits))
        {
            return Task.FromResult(CardTokenResult.Fail("The card number is not valid."));
        }

        if (cvc.Length != 3 || !cvc.All(char.IsDigit))
        {
            return Task.FromResult(CardTokenResult.Fail("The security code is not valid."));
        }

        if (CardExpiry.IsExpired(expMonth, expYear))
        {
            return Task.FromResult(CardTokenResult.Fail("This card has expired."));
        }

        // The test cards keep their behaviour in the token
        var prefix = digits switch
        {
            DeclinedCard => "tok_declined_",
            NoFundsCard => "tok_nofunds_",
            _ => "tok_"
        };

        var token = prefix + Guid.NewGuid().ToString("N");
        return Task.FromResult(new CardTokenResult(true, token, brand, digits[^4..], null));
    }

    public Task<ProviderResult> ChargeAsync(string token, decimal amount)
    {
        if (amount <= 0)
        {
            return Task.FromResult(ProviderResult.Fail("The amount is not valid."));
        }

        if (token.StartsWith("tok_declined_"))
        {
            return Task.FromResult(ProviderResult.Fail("The card was declined."));
        }

        if (token.StartsWith("tok_nofunds_"))
        {
            return Task.FromResult(ProviderResult.Fail("The card has insufficient funds."));
        }

        return Task.FromResult(new ProviderResult(true, "ch_" + Guid.NewGuid().ToString("N"), null));
    }

    public Task<ProviderResult> RefundAsync(string reference, decimal amount)
    {
        if (amount <= 0 || !reference.StartsWith("ch_"))
        {
            return Task.FromResult(ProviderResult.Fail("The refund could not be made."));
        }

        return Task.FromResult(new ProviderResult(true, "re_" + Guid.NewGuid().ToString("N"), null));
    }

    private static string? GetBrand(string digits)
    {
        if (digits.Length < 4)
        {
            return null;
        }

        var firstTwo = int.Parse(digits[..2]);
        var firstFour = int.Parse(digits[..4]);

        if (digits.StartsWith("9792") || firstTwo == 65)
        {
            return CardBrands.Troy;
        }

        if (digits[0] == '4')
        {
            return CardBrands.Visa;
        }

        if (firstTwo is >= 51 and <= 55 || firstFour is >= 2221 and <= 2720)
        {
            return CardBrands.Mastercard;
        }

        return null;
    }

    private static bool PassesLuhn(string digits)
    {
        var sum = 0;
        for (var i = 0; i < digits.Length; i++)
        {
            var digit = digits[digits.Length - 1 - i] - '0';
            if (i % 2 == 1)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }

            sum += digit;
        }

        return sum % 10 == 0;
    }
}
