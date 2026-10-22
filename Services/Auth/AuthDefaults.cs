namespace CoWorkingHub.Services.Auth;

public static class AuthDefaults
{
    public const string AccessCookieName = "CoWorkingHub.Auth";
    public const string RefreshCookieName = "CoWorkingHub.Refresh";

    // Rate limit applied to the sign-in and registration forms (against brute-force attacks).
    public const string RateLimitPolicy = "auth";

    // Short-lived session cookie. When it expires, it is silently renewed with the refresh token.
    public static readonly TimeSpan AccessCookieLifetime = TimeSpan.FromMinutes(15);

    // Refresh token lifetime. On every refresh, the new token gets a fresh 14 days.
    public static readonly TimeSpan RefreshTokenLifetime = TimeSpan.FromDays(14);

    // Two concurrent requests may send the same old token. Reuse within this window is not treated as theft.
    public static readonly TimeSpan ReuseGracePeriod = TimeSpan.FromSeconds(30);
}
