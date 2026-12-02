using System.Security.Claims;
using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Auth;

public class AuthService(
    AppDbContext db,
    IHttpContextAccessor httpContextAccessor,
    IPasswordHasher<User> passwordHasher,
    IAccountEmailService accountEmailService) : IAuthService
{
    // Same message for a wrong email and a wrong password, so we do not reveal which emails are registered.
    private const string InvalidLoginMessage = "Incorrect email or password.";

    private HttpContext Http => httpContextAccessor.HttpContext
        ?? throw new InvalidOperationException("There is no active HTTP request.");

    public async Task<ServiceResult> RegisterAsync(RegisterViewModel model)
    {
        var email = EmailNormalizer.Normalize(model.Email);

        var existing = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (existing is not null && (existing.EmailConfirmedAt is not null || existing.DeletedAt is not null))
        {
            return ServiceResult.Fail("An account with this email address already exists.");
        }

        // Not verified yet: the account goes to whoever verifies the new link
        var user = existing ?? new User { Email = email };
        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
        user.PasswordHash = passwordHasher.HashPassword(user, model.Password);

        if (existing is null)
        {
            db.Users.Add(user);
        }

        await accountEmailService.SendConfirmationAsync(user);
        return ServiceResult.Success();
    }

    public async Task<(ServiceResult Result, bool NeedsVerification)> LoginAsync(LoginViewModel model)
    {
        var email = EmailNormalizer.Normalize(model.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email && u.DeletedAt == null);

        if (user is null)
        {
            // Hash anyway, so the response time does not reveal registered emails.
            passwordHasher.HashPassword(new User(), model.Password);
            return (ServiceResult.Fail(InvalidLoginMessage), false);
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            return (ServiceResult.Fail(InvalidLoginMessage), false);
        }

        if (user.EmailConfirmedAt is null)
        {
            return (ServiceResult.Fail("Please verify your email to sign in."), true);
        }

        // Rehash if the hash uses older settings.
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, model.Password);
        }

        await SignInAsync(user, Guid.CreateVersion7());
        return (ServiceResult.Success(), false);
    }

    public async Task<bool> TryRefreshAsync()
    {
        var rawToken = Http.Request.Cookies[AuthDefaults.RefreshCookieName];
        if (string.IsNullOrEmpty(rawToken))
        {
            return false;
        }

        var now = DateTime.UtcNow;
        var tokenHash = TokenHasher.Hash(rawToken);
        var token = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == tokenHash);

        if (token is null)
        {
            DeleteRefreshCookie();
            return false;
        }

        if (token.RevokedAt is not null)
        {
            if (token.ReplacedByTokenId is not null)
            {
                // Second concurrent request: the first request already got the new cookie, so leave it alone.
                if (now - token.RevokedAt.Value < AuthDefaults.ReuseGracePeriod)
                {
                    return false;
                }

                // A replaced token came back: possible theft, so the whole chain is revoked.
                await db.RefreshTokens
                    .Where(t => t.SessionId == token.SessionId && t.RevokedAt == null)
                    .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTime?)now));
            }

            DeleteRefreshCookie();
            return false;
        }

        var user = token.User;
        if (token.ExpiresAt <= now || user.DeletedAt is not null || token.AuthVersion != user.AuthVersion)
        {
            token.RevokedAt = now;
            await db.SaveChangesAsync();
            DeleteRefreshCookie();
            return false;
        }

        // Only one of two parallel requests can claim the token.
        var claimed = await db.RefreshTokens
            .Where(t => t.Id == token.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTime?)now));

        if (claimed == 0)
        {
            return false;
        }

        await SignInAsync(user, token.SessionId, replacing: token);
        return true;
    }

    public async Task<bool> IsPrincipalValidAsync(ClaimsPrincipal principal)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !int.TryParse(principal.FindFirstValue(AppClaimTypes.AuthVersion), out var authVersion))
        {
            return false;
        }

        return await db.Users.AnyAsync(u =>
            u.Id == userId && u.DeletedAt == null && u.AuthVersion == authVersion);
    }

    public async Task<ClaimsPrincipal?> GetChangedPrincipalAsync(ClaimsPrincipal principal)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) ||
            !Guid.TryParse(principal.FindFirstValue(AppClaimTypes.SessionId), out var sessionId))
        {
            return null;
        }

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null);
        if (user is null)
        {
            return null;
        }

        var fresh = await CreatePrincipalAsync(user, sessionId);
        var oldRoles = principal.FindAll(ClaimTypes.Role).Select(c => c.Value).Order().ToList();
        var newRoles = fresh.FindAll(ClaimTypes.Role).Select(c => c.Value).Order().ToList();

        if (oldRoles.SequenceEqual(newRoles) && principal.FindFirstValue(ClaimTypes.Name) == user.FullName)
        {
            return null;
        }
        return fresh;
    }

    public async Task RefreshClaimsAsync(Guid userId)
    {
        if (!Guid.TryParse(Http.User.FindFirstValue(AppClaimTypes.SessionId), out var sessionId))
        {
            return;
        }

        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null);
        if (user is null)
        {
            return;
        }

        await WriteAccessCookieAsync(user, sessionId);
    }

    public async Task LogoutAsync()
    {
        var sessionId = await FindCurrentSessionIdAsync();
        if (sessionId is not null)
        {
            var now = DateTime.UtcNow;
            await db.RefreshTokens
                .Where(t => t.SessionId == sessionId && t.RevokedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, (DateTime?)now));
        }

        await SignOutAsync();
    }

    public async Task LogoutAllAsync(Guid userId)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user is not null)
        {
            // Once AuthVersion is incremented, old cookies are treated as invalid on the next request.
            user.AuthVersion++;
            await RevokeAllTokensAsync(user.Id, DateTime.UtcNow);
            await db.SaveChangesAsync();
        }

        await SignOutAsync();
    }

    public async Task<ServiceResult> ChangePasswordAsync(Guid userId, ChangePasswordViewModel model)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null);
        if (user is null)
        {
            return ServiceResult.Fail("User not found.");
        }

        if (passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.CurrentPassword)
            == PasswordVerificationResult.Failed)
        {
            return ServiceResult.Fail("Your current password is incorrect.");
        }

        if (passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.NewPassword)
            != PasswordVerificationResult.Failed)
        {
            return ServiceResult.Fail("Your new password cannot be the same as your current password.");
        }

        user.PasswordHash = passwordHasher.HashPassword(user, model.NewPassword);
        user.AuthVersion++;
        await RevokeAllTokensAsync(user.Id, DateTime.UtcNow);

        // Saved together in one SaveChanges
        await SignInAsync(user, Guid.CreateVersion7());
        return ServiceResult.Success();
    }

    // Creates a refresh token and sets both cookies. replacing = refresh of an existing session.
    private async Task SignInAsync(User user, Guid sessionId, RefreshToken? replacing = null)
    {
        var rawToken = TokenHasher.NewToken();
        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            SessionId = sessionId,
            TokenHash = TokenHasher.Hash(rawToken),
            AuthVersion = user.AuthVersion,
            ExpiresAt = DateTime.UtcNow.Add(AuthDefaults.RefreshTokenLifetime)
        };
        db.RefreshTokens.Add(refreshToken);

        if (replacing is not null)
        {
            replacing.RevokedAt ??= DateTime.UtcNow;
            replacing.ReplacedByTokenId = refreshToken.Id;
        }

        // Database first: if saving fails, the user does not get a cookie.
        await db.SaveChangesAsync();

        await WriteAccessCookieAsync(user, sessionId);
        Http.Response.Cookies.Append(AuthDefaults.RefreshCookieName, rawToken, new CookieOptions
        {
            HttpOnly = true,
            // Docker runs on plain HTTP
            Secure = Http.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            Path = "/",
            Expires = refreshToken.ExpiresAt
        });
    }

    private async Task WriteAccessCookieAsync(User user, Guid sessionId)
    {
        var principal = await CreatePrincipalAsync(user, sessionId);
        var now = DateTimeOffset.UtcNow;

        await Http.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, new AuthenticationProperties
        {
            IsPersistent = true,
            IssuedUtc = now,
            ExpiresUtc = now.Add(AuthDefaults.AccessCookieLifetime),
            AllowRefresh = false
        });

        // Lets the rest of this request see the user
        Http.User = principal;
    }

    private async Task<ClaimsPrincipal> CreatePrincipalAsync(User user, Guid sessionId)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new(AppClaimTypes.AuthVersion, user.AuthVersion.ToString()),
            new(AppClaimTypes.SessionId, sessionId.ToString())
        };

        if (user.IsSystemAdmin)
        {
            claims.Add(new Claim(ClaimTypes.Role, AppRoles.Admin));
        }

        if (await db.VenueStaff.AnyAsync(s => s.UserId == user.Id && s.IsActive))
        {
            claims.Add(new Claim(ClaimTypes.Role, AppRoles.VenueStaff));
        }

        var companyRole = await db.CompanyMemberships.ActiveMembership()
            .Where(m => m.UserId == user.Id)
            .Select(m => (CompanyRole?)m.Role)
            .FirstOrDefaultAsync();
        if (companyRole is not null)
        {
            claims.Add(new Claim(ClaimTypes.Role, AppRoles.CompanyMember));
        }

        if (companyRole == CompanyRole.Admin)
        {
            claims.Add(new Claim(ClaimTypes.Role, AppRoles.CompanyAdmin));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        return new ClaimsPrincipal(identity);
    }

    private async Task<Guid?> FindCurrentSessionIdAsync()
    {
        if (Guid.TryParse(Http.User.FindFirstValue(AppClaimTypes.SessionId), out var sessionId))
        {
            return sessionId;
        }

        // The session cookie may have expired; the user is found from the refresh cookie.
        var rawToken = Http.Request.Cookies[AuthDefaults.RefreshCookieName];
        if (string.IsNullOrEmpty(rawToken))
        {
            return null;
        }

        var tokenHash = TokenHasher.Hash(rawToken);
        return await db.RefreshTokens
            .Where(t => t.TokenHash == tokenHash)
            .Select(t => (Guid?)t.SessionId)
            .FirstOrDefaultAsync();
    }

    // Saved by the caller's SaveChanges
    private async Task RevokeAllTokensAsync(Guid userId, DateTime now)
    {
        var activeTokens = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ToListAsync();

        foreach (var token in activeTokens)
        {
            token.RevokedAt = now;
        }
    }

    private async Task SignOutAsync()
    {
        await Http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        DeleteRefreshCookie();
        Http.User = new ClaimsPrincipal(new ClaimsIdentity());
    }

    private void DeleteRefreshCookie()
    {
        Http.Response.Cookies.Delete(AuthDefaults.RefreshCookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = Http.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/"
        });
    }
}
