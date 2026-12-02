using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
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

    // 6-digit code for deleting the account or closing the company, at most one per minute
    Task<ServiceResult> SendCodeAsync(Guid userId, UserTokenPurpose purpose);

    // Closing the dialog makes the code invalid
    Task CancelCodeAsync(Guid userId, UserTokenPurpose purpose);

    // Marks the code used; 5 wrong codes make it invalid
    Task<ServiceResult> UseCodeAsync(Guid userId, UserTokenPurpose purpose, string? code);
}
