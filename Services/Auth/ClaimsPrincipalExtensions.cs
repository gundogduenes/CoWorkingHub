using System.Security.Claims;

namespace CoWorkingHub.Services.Auth;

public static class ClaimsPrincipalExtensions
{
    // Id of the signed-in user. Call only where [Authorize] applies.
    public static Guid GetUserId(this ClaimsPrincipal principal) =>
        Guid.Parse(principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The user is not signed in."));
}
