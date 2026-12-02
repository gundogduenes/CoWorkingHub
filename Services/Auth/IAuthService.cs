using System.Security.Claims;
using CoWorkingHub.ViewModels.Account;

namespace CoWorkingHub.Services.Auth;

public interface IAuthService
{
    // Creates an account and sends the verification email; the user is not signed in.
    Task<ServiceResult> RegisterAsync(RegisterViewModel model);

    // NeedsVerification: the password is right but the email is not verified.
    Task<(ServiceResult Result, bool NeedsVerification)> LoginAsync(LoginViewModel model);

    // Called by the middleware when the session cookie has expired.
    Task<bool> TryRefreshAsync();

    // Checked on every request.
    Task<bool> IsPrincipalValidAsync(ClaimsPrincipal principal);

    // Returns a new principal when the user's roles or name changed in the database, otherwise null.
    Task<ClaimsPrincipal?> GetChangedPrincipalAsync(ClaimsPrincipal principal);

    // Rewrites the cookie after a name or role change.
    Task RefreshClaimsAsync(Guid userId);

    // Signs out of this device only.
    Task LogoutAsync();

    // Increments AuthVersion and revokes all refresh tokens, so every device is signed out.
    Task LogoutAllAsync(Guid userId);

    // Signs out the other devices; this device continues with a new session.
    Task<ServiceResult> ChangePasswordAsync(Guid userId, ChangePasswordViewModel model);
}
