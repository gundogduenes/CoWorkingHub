using CoWorkingHub.Services.Auth;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace CoWorkingHub.Middleware;

// Signs the user back in with the refresh token when the session cookie has expired.
public class RefreshTokenMiddleware(RequestDelegate next)
{
    // IAuthService is scoped, so it is injected per request.
    public async Task InvokeAsync(HttpContext context, IAuthService authService)
    {
        if (context.User.Identity?.IsAuthenticated != true &&
            context.Request.Cookies.ContainsKey(AuthDefaults.RefreshCookieName) &&
            IsControllerRequest(context))
        {
            await authService.TryRefreshAsync();
        }

        await next(context);
    }

    // Static files do not need the session
    private static bool IsControllerRequest(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() is not null;
}
