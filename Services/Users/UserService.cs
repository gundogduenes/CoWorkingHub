using CoWorkingHub.Data;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Bookings;
using CoWorkingHub.ViewModels.Account;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Users;

public class UserService(AppDbContext db, IAuthService authService, IBookingService bookingService) : IUserService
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

        // One SessionId chain per signed-in device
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

        user.FirstName = model.FirstName.Trim();
        user.LastName = model.LastName.Trim();
        user.Phone = string.IsNullOrWhiteSpace(model.Phone) ? null : model.Phone.Trim();
        await db.SaveChangesAsync();

        // The name in the menu comes from the cookie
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

        if (user.IsSystemAdmin)
        {
            return ServiceResult.Fail("The system administrator account cannot be deleted.");
        }

        // A company or venue cannot be left without a manager.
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

        // Upcoming bookings are cancelled with a full refund
        await bookingService.CancelUpcomingForDeletedUserAsync(userId);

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

        await db.SaveChangesAsync();

        await authService.LogoutAllAsync(userId);
        return ServiceResult.Success();
    }
}
