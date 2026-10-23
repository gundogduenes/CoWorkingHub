using System.Security.Claims;
using CoWorkingHub.ViewModels.Account;

namespace CoWorkingHub.Services.Auth;

public interface IAuthService
{
    // Creates an account and signs the user in.
    Task<ServiceResult> RegisterAsync(RegisterViewModel model);

    Task<ServiceResult> LoginAsync(LoginViewModel model);

    // Called by the middleware when the session cookie has expired.
    Task<bool> TryRefreshAsync();

    // Checked on every request.
    Task<bool> IsPrincipalValidAsync(ClaimsPrincipal principal);

    // Rewrites the cookie after a name or role change.
    Task RefreshClaimsAsync(Guid userId);

    // Signs out of this device only.
    Task LogoutAsync();

    // Increments AuthVersion and revokes all refresh tokens, so every device is signed out.
    Task LogoutAllAsync(Guid userId);

    // Signs out the other devices; this device continues with a new session.
    Task<ServiceResult> ChangePasswordAsync(Guid userId, ChangePasswordViewModel model);
}
