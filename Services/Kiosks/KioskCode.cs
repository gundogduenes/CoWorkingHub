using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace CoWorkingHub.Services.Kiosks;

// The code on the kiosk screen; it changes every 15 seconds and after every scan
public static class KioskCode
{
    public const int Seconds = 15;
    private const string Letters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    // Scans per kiosk, kept in memory; a scan makes the shown code stop working
    private static readonly ConcurrentDictionary<Guid, int> Scans = new();

    public static (string Code, int SecondsLeft) Current(Guid kioskId, string deviceKeyHash)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var window = now / Seconds;
        var secondsLeft = (int)(Seconds - now % Seconds);
        var scans = Scans.GetValueOrDefault(kioskId);

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(deviceKeyHash));
        var bytes = hmac.ComputeHash(Encoding.UTF8.GetBytes($"{window}:{scans}"));
        var code = new string(bytes.Take(6).Select(b => Letters[b % Letters.Length]).ToArray());

        return (code, secondsLeft);
    }

    public static bool IsCurrent(Guid kioskId, string deviceKeyHash, string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return false;
        }

        return Current(kioskId, deviceKeyHash).Code == code.Trim().ToUpperInvariant();
    }

    public static void Renew(Guid kioskId)
    {
        Scans.AddOrUpdate(kioskId, 1, (_, count) => count + 1);
    }

    public static string Hash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}
