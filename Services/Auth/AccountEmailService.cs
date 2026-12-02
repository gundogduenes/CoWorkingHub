using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Email;
using CoWorkingHub.Services.Notifications;
using CoWorkingHub.ViewModels.Account;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;

namespace CoWorkingHub.Services.Auth;

public class AccountEmailService(
    AppDbContext db,
    IEmailSender emailSender,
    ILinkService linkService,
    INotificationService notificationService,
    IPasswordHasher<User> passwordHasher) : IAccountEmailService
{
    private static readonly TimeSpan ConfirmLifetime = TimeSpan.FromHours(24);
    private static readonly TimeSpan ResetLifetime = TimeSpan.FromHours(1);
    private static readonly TimeSpan ResendWait = TimeSpan.FromMinutes(1);
    public static readonly TimeSpan CodeLifetime = TimeSpan.FromMinutes(3);
    private const int MaxCodeAttempts = 5;
    private const string InvalidLink = "This link is invalid or has expired.";

    public async Task SendConfirmationAsync(User user)
    {
        var token = await CreateTokenAsync(user.Id, UserTokenPurpose.ConfirmEmail, ConfirmLifetime);
        var link = linkService.Action("ConfirmEmail", "Account", new { token });
        await emailSender.SendAsync(user.Email, "Verify your email", EmailTemplates.ConfirmEmail(user.FirstName, link));
    }

    public async Task ResendConfirmationAsync(string email)
    {
        var user = await FindUserAsync(email);
        if (user is null || user.EmailConfirmedAt is not null
            || await SentRecentlyAsync(user.Id, UserTokenPurpose.ConfirmEmail))
        {
            return;
        }

        await SendConfirmationAsync(user);
    }

    public async Task<ServiceResult> ConfirmEmailAsync(string? token)
    {
        var record = await FindTokenAsync(UserTokenPurpose.ConfirmEmail, token);
        if (record is null)
        {
            return ServiceResult.Fail(InvalidLink);
        }

        var now = DateTime.UtcNow;
        record.UsedAt = now;
        record.User.EmailConfirmedAt ??= now;

        // Staff invitations can be sent before the account exists
        if (await db.StaffInvitations.AnyAsync(i => i.Email == record.User.Email
                && i.Status == InvitationStatus.Pending && i.ExpiresAt > now))
        {
            notificationService.Add(record.UserId, "Staff invitation", "You have a staff invitation. See My Invitations.");
        }

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task SendPasswordResetAsync(string email)
    {
        var user = await FindUserAsync(email);
        if (user is null || await SentRecentlyAsync(user.Id, UserTokenPurpose.ResetPassword))
        {
            return;
        }

        var token = await CreateTokenAsync(user.Id, UserTokenPurpose.ResetPassword, ResetLifetime);
        var link = linkService.Action("ResetPassword", "Account", new { token });
        await emailSender.SendAsync(user.Email, "Reset your password", EmailTemplates.ResetPassword(user.FirstName, link));
    }

    public async Task<bool> IsResetTokenValidAsync(string? token)
    {
        return await FindTokenAsync(UserTokenPurpose.ResetPassword, token) is not null;
    }

    public async Task<ServiceResult> ResetPasswordAsync(ResetPasswordViewModel model)
    {
        var record = await FindTokenAsync(UserTokenPurpose.ResetPassword, model.Token);
        if (record is null)
        {
            return ServiceResult.Fail(InvalidLink);
        }

        var now = DateTime.UtcNow;
        var user = record.User;
        record.UsedAt = now;
        user.PasswordHash = passwordHasher.HashPassword(user, model.NewPassword);
        // The link came to this address, so it is verified too
        user.EmailConfirmedAt ??= now;

        // Old cookies and refresh tokens stop working
        user.AuthVersion++;
        await db.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTime?)now));

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SendCodeAsync(Guid userId, UserTokenPurpose purpose)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null);
        if (user is null)
        {
            return ServiceResult.Fail("User not found.");
        }

        if (await SentRecentlyAsync(userId, purpose))
        {
            return ServiceResult.Fail("Wait a minute before asking for a new code.");
        }

        var now = DateTime.UtcNow;
        await db.UserTokens
            .Where(t => t.UserId == userId && t.Purpose == purpose && t.UsedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, (DateTime?)now));

        var code = RandomNumberGenerator.GetInt32(0, 1000000).ToString("D6");
        db.UserTokens.Add(new UserToken
        {
            UserId = userId,
            Purpose = purpose,
            TokenHash = TokenHasher.Hash(code),
            ExpiresAt = now.Add(CodeLifetime)
        });
        await db.SaveChangesAsync();

        if (purpose == UserTokenPurpose.CloseCompany)
        {
            await emailSender.SendAsync(user.Email, "Your company closing code", EmailTemplates.ActionCode(user.FirstName, code, "close your company"));
        }
        else
        {
            await emailSender.SendAsync(user.Email, "Your account deletion code", EmailTemplates.ActionCode(user.FirstName, code, "delete your account"));
        }
        return ServiceResult.Success();
    }

    public async Task CancelCodeAsync(Guid userId, UserTokenPurpose purpose)
    {
        var now = DateTime.UtcNow;
        await db.UserTokens
            .Where(t => t.UserId == userId && t.Purpose == purpose && t.UsedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, (DateTime?)now));
    }

    public async Task<ServiceResult> UseCodeAsync(Guid userId, UserTokenPurpose purpose, string? code)
    {
        const string WrongCode = "The code is wrong or expired.";
        var now = DateTime.UtcNow;
        var record = await db.UserTokens
            .Where(t => t.UserId == userId && t.Purpose == purpose && t.UsedAt == null && t.ExpiresAt > now)
            .OrderByDescending(t => t.CreatedAt)
            .FirstOrDefaultAsync();
        if (record is null)
        {
            return ServiceResult.Fail(WrongCode);
        }

        if (string.IsNullOrWhiteSpace(code) || TokenHasher.Hash(code.Trim()) != record.TokenHash)
        {
            record.FailedAttempts++;
            if (record.FailedAttempts >= MaxCodeAttempts)
            {
                record.UsedAt = now;
                await db.SaveChangesAsync();
                return ServiceResult.Fail("Too many wrong codes. Please ask for a new code.");
            }

            await db.SaveChangesAsync();
            return ServiceResult.Fail(WrongCode);
        }

        record.UsedAt = now;
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // A new link makes the older ones invalid
    private async Task<string> CreateTokenAsync(Guid userId, UserTokenPurpose purpose, TimeSpan lifetime)
    {
        var now = DateTime.UtcNow;
        await db.UserTokens
            .Where(t => t.UserId == userId && t.Purpose == purpose && t.UsedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.UsedAt, (DateTime?)now));

        var rawToken = TokenHasher.NewToken();
        db.UserTokens.Add(new UserToken
        {
            UserId = userId,
            Purpose = purpose,
            TokenHash = TokenHasher.Hash(rawToken),
            ExpiresAt = now.Add(lifetime)
        });
        await db.SaveChangesAsync();

        return rawToken;
    }

    private Task<bool> SentRecentlyAsync(Guid userId, UserTokenPurpose purpose)
    {
        var since = DateTime.UtcNow - ResendWait;
        return db.UserTokens.AnyAsync(t => t.UserId == userId && t.Purpose == purpose && t.CreatedAt > since);
    }

    private Task<User?> FindUserAsync(string email)
    {
        var normalized = EmailNormalizer.Normalize(email);
        return db.Users.FirstOrDefaultAsync(u => u.Email == normalized && u.DeletedAt == null);
    }

    private async Task<UserToken?> FindTokenAsync(UserTokenPurpose purpose, string? rawToken)
    {
        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return null;
        }

        var now = DateTime.UtcNow;
        var hash = TokenHasher.Hash(rawToken);
        return await db.UserTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash && t.Purpose == purpose && t.UsedAt == null
                && t.ExpiresAt > now && t.User.DeletedAt == null);
    }
}
