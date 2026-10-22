namespace CoWorkingHub.Services.Auth;

// Non-standard claim names. The standard ones (Id, name, email, role) come from ClaimTypes.
public static class AppClaimTypes
{
    public const string AuthVersion = "auth_version";
    public const string SessionId = "session_id";
}
