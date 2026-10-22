using CoWorkingHub.Services.Auth;
using Microsoft.AspNetCore.Mvc.Controllers;

namespace CoWorkingHub.Middleware;

// If there is no session cookie (the 15 minutes have passed) but there is a refresh cookie, silently signs the user back in.
// Runs between Authentication and Authorization, so the user is ready before the [Authorize] check.
public class RefreshTokenMiddleware(RequestDelegate next)
{
    // The scoped service (IAuthService) is injected here rather than in the constructor, because the middleware is a single instance for the app's lifetime.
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

    // Static file requests (CSS, JS, images) skip the database; the session is refreshed only on page requests.
    private static bool IsControllerRequest(HttpContext context) =>
        context.GetEndpoint()?.Metadata.GetMetadata<ControllerActionDescriptor>() is not null;
}
