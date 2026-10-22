using CoWorkingHub.Data;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.ViewModels.Account;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Users;

public class UserService(AppDbContext db, IAuthService authService) : IUserService
{
    public async Task<ProfileViewModel?> GetProfileAsync(Guid userId)
    {
        var now = DateTime.UtcNow;

        var profile = await db.Users
            .Where(u => u.Id == userId && u.DeletedAt == null)
            .Select(u => new ProfileViewModel
            {
                FirstName = u.FirstName,
                LastName = u.LastName,
                Email = u.Email,
                Phone = u.Phone
            })
            .FirstOrDefaultAsync();

        if (profile is null)
        {
            return null;
        }

        // Each sign-in is a separate SessionId chain; the number of chains with an active token = the number of signed-in devices.
        profile.ActiveSessionCount = await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null && t.ExpiresAt > now)
            .Select(t => t.SessionId)
            .Distinct()
            .CountAsync();

        return profile;
    }

    public async Task<ServiceResult> UpdateProfileAsync(Guid userId, ProfileViewModel model)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null);
        if (user is null)
        {
            return ServiceResult.Fail("User not found.");
        }

        // The email is not changed, even if it is posted by the form.
        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
        await db.SaveChangesAsync();

        // The name in the top menu is read from the cookie, so the cookie is rewritten with the new name.
        await authService.RefreshClaimsAsync(userId);
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAccountAsync(Guid userId)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId && u.DeletedAt == null);
        if (user is null)
        {
            return ServiceResult.Fail("User not found.");
        }

        // The system administrator is created by the seed; if it were deleted, nobody could manage the platform.
        if (user.IsSystemAdmin)
        {
            return ServiceResult.Fail("The system administrator account cannot be deleted.");
        }

        // If a company or venue manager leaves, the company or venue is left without a manager.
        var isCompanyAdmin = await db.CompanyMemberships.AnyAsync(m =>
            m.UserId == userId && m.EndedAt == null && m.Role == CompanyRole.Admin && m.Company.ClosedAt == null);
        if (isCompanyAdmin)
        {
            return ServiceResult.Fail("You cannot delete your account because you are a company manager. Please transfer the manager role or close the company first.");
        }

        var isVenueManager = await db.VenueStaff.AnyAsync(s =>
            s.UserId == userId && s.IsActive && s.Role == VenueStaffRole.Manager);
        if (isVenueManager)
        {
            return ServiceResult.Fail("You cannot delete your account because you are a venue manager. Please transfer the manager role first.");
        }

        var now = DateTime.UtcNow;
        user.DeletedAt = now;

        var memberships = await db.CompanyMemberships
            .Where(m => m.UserId == userId && m.EndedAt == null)
            .ToListAsync();
        foreach (var membership in memberships)
        {
            membership.EndedAt = now;
        }

        var staffRoles = await db.VenueStaff
            .Where(s => s.UserId == userId && s.IsActive)
            .ToListAsync();
        foreach (var staff in staffRoles)
        {
            staff.IsActive = false;
        }

        // TODO (Bookings module): cancel upcoming bookings and apply the refund rules.

        await db.SaveChangesAsync();

        // Signs out of all devices.
        await authService.LogoutAllAsync(userId);
        return ServiceResult.Success();
    }
}
