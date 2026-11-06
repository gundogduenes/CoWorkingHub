using System.Security.Cryptography;
using System.Text;

namespace CoWorkingHub.Services.Kiosks;

// The code on the kiosk screen; it changes every 15 seconds
public static class KioskCode
{
    public const int Seconds = 15;
    private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static (string Code, int SecondsLeft) Current(string deviceKeyHash)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var window = now / Seconds;
        var secondsLeft = (int)(Seconds - now % Seconds);

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(deviceKeyHash));
        var bytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(window.ToString()));
        var code = new string(bytes.Take(6).Select(b => Letters[b % Letters.Length]).ToArray());

        return (code, secondsLeft);
    }

    public static bool IsCurrent(string deviceKeyHash, string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        return Current(deviceKeyHash).Code == code.Trim().ToUpperInvariant();
    }

    public static string Hash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}
