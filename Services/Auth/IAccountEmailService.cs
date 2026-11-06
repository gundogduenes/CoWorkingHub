using CoWorkingHub.Models;
using CoWorkingHub.ViewModels.Account;

namespace CoWorkingHub.Services.Auth;

// Email verification and password reset links
public interface IAccountEmailService
{
    // Saves the user too if it is new
    Task SendConfirmationAsync(User user);

    // At most one email per minute
    Task ResendConfirmationAsync(string email);

    Task<ServiceResult> ConfirmEmailAsync(string? token);

    // Sends nothing if there is no account, without saying so
    Task SendPasswordResetAsync(string email);

    Task<bool> IsResetTokenValidAsync(string? token);

    // Signs the user out on every device
    Task<ServiceResult> ResetPasswordAsync(ResetPasswordViewModel model);
}
