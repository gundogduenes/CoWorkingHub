using System.Buffers.Text;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.ViewModels.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Auth;

public class AuthService(
    AppDbContext db,
    IHttpContextAccessor httpContextAccessor,
    IPasswordHasher<User> passwordHasher) : IAuthService
{
    // Same message for a wrong email and a wrong password, so we do not reveal which emails are registered.
    private const string InvalidLoginMessage = "Incorrect email or password.";

    private HttpContext Http => httpContextAccessor.HttpContext
        ?? throw new InvalidOperationException("There is no active HTTP request.");

    public async Task<ServiceResult> RegisterAsync(RegisterViewModel model)
    {
        var email = EmailNormalizer.Normalize(model.Email);

        if (await db.Users.AnyAsync(u => u.Email == email))
        {
            return ServiceResult.Fail("An account with this email address already exists.");
        }

        var user = new User
        {
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            Email = email,
            Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim()
        };
        user.PasswordHash = passwordHasher.HashPassword(user, model.Password);

        db.Users.Add(user);
        await SignInAsync(user, Guid.CreateVersion7());

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> LoginAsync(LoginViewModel model)
    {
        var email = EmailNormalizer.Normalize(model.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email && u.DeletedAt == null);

        if (user is null)
        {
            // A hash is computed even when the user does not exist, so response time does not reveal whether the email is registered.
            passwordHasher.HashPassword(new User(), model.Password);
            return ServiceResult.Fail(InvalidLoginMessage);
        }

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            return ServiceResult.Fail(InvalidLoginMessage);
        }

        // If the hash was created with older algorithm settings, it is rehashed with the current settings.
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, model.Password);
        }

        await SignInAsync(user, Guid.CreateVersion7());
        return ServiceResult.Success();
    }

    public async Task<bool> TryRefreshAsync()
    {
        var rawToken = Http.Request.Cookies[AuthDefaults.RefreshCookieName];
        if (string.IsNullOrEmpty(rawToken))
        {
            return false;
        }

        var now = DateTime.UtcNow;
        var tokenHash = HashToken(rawToken);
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

                // An old token that has already been replaced came back: the token may have been stolen.
                // The whole chain from that sign-in is revoked, and the real owner signs in again too.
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

        // Conditionally mark the token as "used". If two requests arrive at the same time, only one wins.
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

        // The password, AuthVersion, revoked tokens and this device's new token are saved in a single SaveChanges call.
        await SignInAsync(user, Guid.CreateVersion7());
        return ServiceResult.Success();
    }

    // Shared sign-in step: creates a refresh token, saves it to the database and sets both cookies.
    // If replacing is set, this is a refresh: the old token is linked to the new one (same SessionId chain).
    private async Task SignInAsync(User user, Guid sessionId, RefreshToken? replacing = null)
    {
        var rawToken = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        var refreshToken = new RefreshToken
        {
            UserId = user.Id,
            SessionId = sessionId,
            TokenHash = HashToken(rawToken),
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
            // Secure on HTTPS; the Docker container runs on plain HTTP, so the cookie must work there too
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

        // SignInAsync only writes the cookie to the response; this lets the rest of this request see the user too.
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

        if (await db.CompanyMemberships.AnyAsync(m =>
                m.UserId == user.Id && m.EndedAt == null && m.Company.ClosedAt == null))
        {
            claims.Add(new Claim(ClaimTypes.Role, AppRoles.CompanyMember));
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

        var tokenHash = HashToken(rawToken);
        return await db.RefreshTokens
            .Where(t => t.TokenHash == tokenHash)
            .Select(t => (Guid?)t.SessionId)
            .FirstOrDefaultAsync();
    }

    // Revoked tokens are tracked and saved together with the calling method's SaveChanges.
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

    // The database stores the token's SHA-256 hash, not the token itself (64 hex characters).
    private static string HashToken(string rawToken) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));
}
