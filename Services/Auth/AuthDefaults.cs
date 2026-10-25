namespace CoWorkingHub.Services.Auth;

public static class AuthDefaults
{
    public const string AccessCookieName = "CoWorkingHub.Auth";
    public const string RefreshCookieName = "CoWorkingHub.Refresh";

    // Against brute-force attacks
    public const string RateLimitPolicy = "auth";

    // Short session cookie, renewed with the refresh token
    public static readonly TimeSpan AccessCookieLifetime = TimeSpan.FromMinutes(15);

    // Refresh token lifetime. On every refresh, the new token gets a fresh 14 days.
    public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(14);

    // Two parallel requests may send the same old token; this is not treated as theft.
    public static readonly TimeSpan ReuseGracePeriod = TimeSpan.FromSeconds(30);
}
