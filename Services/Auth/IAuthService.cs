using System.Security.Claims;
using CoWorkingHub.ViewModels.Account;

namespace CoWorkingHub.Services.Auth;

public interface IAuthService
{
    // Creates an account and signs the user in.
    Task<ServiceResult> RegisterAsync(RegisterViewModel model);

    Task<ServiceResult> LoginAsync(LoginViewModel model);

    // If there is no session cookie, starts a new session using the refresh token cookie. Called by the middleware.
    Task<bool> TryRefreshAsync();

    // Does the cookie's AuthVersion match the database, and is the user not deleted? Checked on every request.
    Task<bool> IsPrincipalValidAsync(ClaimsPrincipal principal);

    // Rewrites the cookie for the same session when the name or roles change (does not issue a new refresh token).
    Task RefreshClaimsAsync(Guid userId);

    // Signs out of this device only.
    Task LogoutAsync();

    // Increments AuthVersion and revokes all refresh tokens, so every device is signed out.
    Task LogoutAllAsync(Guid userId);

    // When the password changes, other devices are signed out and this device continues with a new session.
    Task<ServiceResult> ChangePasswordAsync(Guid userId, ChangePasswordViewModel model);
}
