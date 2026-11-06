using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Email;
using CoWorkingHub.Services.Notifications;
using CoWorkingHub.ViewModels.Companies;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Venues;

public class StaffService(
    AppDbContext db,
    IVenueAccessService accessService,
    INotificationService notificationService,
    IEmailSender emailSender,
    ILinkService linkService) : IStaffService
{
    private const int InvitationValidDays = 7;
    private const string NotManager = "Only a venue manager can change this.";
    private const string NotFound = "Staff member not found.";
    private const string LastManager = "A venue needs at least one manager.";
    private const string InvitationNotFound = "Invitation not found.";

    public async Task<StaffIndexViewModel> GetIndexAsync(Guid userId, Guid venueId, bool isManager)
    {
        var members = await db.VenueStaff
            .Where(s => s.VenueId == venueId && s.IsActive)
            .OrderBy(s => s.Role)
            .ThenBy(s => s.User.FirstName)
            .ThenBy(s => s.User.LastName)
            .Select(s => new StaffMemberViewModel
            {
                Id = s.Id,
                FullName = s.User.FirstName + " " + s.User.LastName,
                Email = s.User.Email,
                Role = s.Role,
                CreatedAt = s.CreatedAt,
                IsMe = s.UserId == userId
            })
            .ToListAsync();

        var invitations = new List<StaffInvitationItemViewModel>();
        if (isManager)
        {
            var now = DateTime.UtcNow;
            invitations = await db.StaffInvitations
                .Where(i => i.VenueId == venueId && i.Status == InvitationStatus.Pending && i.ExpiresAt > now)
                .OrderByDescending(i => i.CreatedAt)
                .Select(i => new StaffInvitationItemViewModel
                {
                    Id = i.Id,
                    Email = i.Email,
                    InvitedByName = i.InvitedBy.FirstName + " " + i.InvitedBy.LastName,
                    CreatedAt = i.CreatedAt,
                    ExpiresAt = i.ExpiresAt
                })
                .ToListAsync();

            foreach (var item in invitations)
            {
                item.CreatedAt = TurkeyTime.ToLocal(item.CreatedAt);
                item.ExpiresAt = TurkeyTime.ToLocal(item.ExpiresAt);
            }
        }

        return new StaffIndexViewModel
        {
            IsManager = isManager,
            ManagerCount = members.Count(m => m.Role == VenueStaffRole.Manager),
            Members = members,
            Invitations = invitations
        };
    }

    public async Task<ServiceResult> InviteAsync(Guid userId, Guid venueId, string email)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var normalized = EmailNormalizer.Normalize(email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalized && u.DeletedAt == null);
        if (user is not null)
        {
            var blockedReason = await GetBlockedReasonAsync(user.Id, venueId);
            if (blockedReason is not null)
            {
                return ServiceResult.Fail(blockedReason);
            }
        }

        var now = DateTime.UtcNow;
        if (await db.StaffInvitations.AnyAsync(i => i.VenueId == venueId && i.Email == normalized
                && i.Status == InvitationStatus.Pending && i.ExpiresAt > now))
        {
            return ServiceResult.Fail("This person already has a pending invitation.");
        }

        var venue = await db.Venues.FirstAsync(v => v.Id == venueId);
        var invitedByName = await db.Users.Where(u => u.Id == userId).Select(u => u.FirstName + " " + u.LastName).FirstAsync();

        db.StaffInvitations.Add(new StaffInvitation
        {
            VenueId = venueId,
            InvitedById = userId,
            Email = normalized,
            ExpiresAt = now.AddDays(InvitationValidDays)
        });
        if (user is not null)
        {
            notificationService.Add(user.Id, "Staff invitation", $"{venue.Name} invited you to join its staff. See My Invitations.");
        }

        await db.SaveChangesAsync();

        // Without an account the link opens the register page
        var link = user is not null
            ? linkService.Action("Index", "Invitations")
            : linkService.Action("Register", "Account", new { email = normalized });
        await emailSender.SendAsync(normalized, $"Staff invitation from {venue.Name}",
            EmailTemplates.StaffInvitation(venue.Name, invitedByName, link, user is not null));

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> CancelInvitationAsync(Guid userId, Guid venueId, Guid invitationId)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var invitation = await db.StaffInvitations.FirstOrDefaultAsync(i => i.Id == invitationId && i.VenueId == venueId);
        if (invitation is null || invitation.Status != InvitationStatus.Pending)
        {
            return ServiceResult.Fail("Only pending invitations can be cancelled.");
        }

        invitation.Status = InvitationStatus.Cancelled;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> MakeManagerAsync(Guid userId, Guid venueId, Guid staffId)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var member = await FindAsync(venueId, staffId);
        if (member is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        member.Role = VenueStaffRole.Manager;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> MakeStaffAsync(Guid userId, Guid venueId, Guid staffId)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var member = await FindAsync(venueId, staffId);
        if (member is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (member.Role == VenueStaffRole.Manager && await IsLastManagerAsync(venueId))
        {
            return ServiceResult.Fail(LastManager);
        }

        member.Role = VenueStaffRole.Staff;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RemoveAsync(Guid userId, Guid venueId, Guid staffId)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var member = await FindAsync(venueId, staffId);
        if (member is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (member.Role == VenueStaffRole.Manager && await IsLastManagerAsync(venueId))
        {
            return ServiceResult.Fail(LastManager);
        }

        // Kept for history; access ends at once
        member.IsActive = false;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<List<MyStaffInvitationItemViewModel>> GetMyInvitationsAsync(Guid userId)
    {
        var now = DateTime.UtcNow;
        var email = await db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstAsync();

        var items = await db.StaffInvitations
            .Where(i => i.Email == email && i.Status == InvitationStatus.Pending && i.ExpiresAt > now)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new MyStaffInvitationItemViewModel
            {
                Id = i.Id,
                VenueName = i.Venue.Name,
                VenueCity = i.Venue.City,
                InvitedByName = i.InvitedBy.FirstName + " " + i.InvitedBy.LastName,
                CreatedAt = i.CreatedAt,
                ExpiresAt = i.ExpiresAt
            })
            .ToListAsync();

        foreach (var item in items)
        {
            item.CreatedAt = TurkeyTime.ToLocal(item.CreatedAt);
            item.ExpiresAt = TurkeyTime.ToLocal(item.ExpiresAt);
        }

        return items;
    }

    public async Task<ServiceResult> AcceptInvitationAsync(Guid userId, Guid invitationId)
    {
        var invitation = await FindMyInvitationAsync(userId, invitationId);
        if (invitation is null)
        {
            return ServiceResult.Fail(InvitationNotFound);
        }

        // Checked again, things may have changed since the invitation
        var blockedReason = await GetBlockedReasonAsync(userId, invitation.VenueId);
        if (blockedReason is not null)
        {
            return ServiceResult.Fail(blockedReason);
        }

        var record = await db.VenueStaff.FirstOrDefaultAsync(s => s.VenueId == invitation.VenueId && s.UserId == userId);
        if (record is null)
        {
            db.VenueStaff.Add(new VenueStaff { VenueId = invitation.VenueId, UserId = userId, Role = VenueStaffRole.Staff });
        }
        else
        {
            record.IsActive = true;
            record.Role = VenueStaffRole.Staff;
        }

        invitation.Status = InvitationStatus.Accepted;
        invitation.RespondedAt = DateTime.UtcNow;

        var userName = await db.Users.Where(u => u.Id == userId).Select(u => u.FirstName + " " + u.LastName).FirstAsync();
        var managerIds = await db.VenueStaff
            .Where(s => s.VenueId == invitation.VenueId && s.IsActive && s.Role == VenueStaffRole.Manager)
            .Select(s => s.UserId)
            .ToListAsync();
        foreach (var managerId in managerIds)
        {
            notificationService.Add(managerId, "Invitation accepted", $"{userName} joined the staff of {invitation.Venue.Name}.");
        }

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RejectInvitationAsync(Guid userId, Guid invitationId)
    {
        var invitation = await FindMyInvitationAsync(userId, invitationId);
        if (invitation is null)
        {
            return ServiceResult.Fail(InvitationNotFound);
        }

        invitation.Status = InvitationStatus.Rejected;
        invitation.RespondedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    // A pending, valid invitation sent to the user's email
    private async Task<StaffInvitation?> FindMyInvitationAsync(Guid userId, Guid invitationId)
    {
        var now = DateTime.UtcNow;
        var email = await db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstAsync();

        return await db.StaffInvitations
            .Include(i => i.Venue)
            .FirstOrDefaultAsync(i => i.Id == invitationId && i.Email == email
                && i.Status == InvitationStatus.Pending && i.ExpiresAt > now);
    }

    // Admins and company members can't be staff
    private async Task<string?> GetBlockedReasonAsync(Guid userId, Guid venueId)
    {
        if (await db.Users.AnyAsync(u => u.Id == userId && u.IsSystemAdmin))
        {
            return "An admin account can't be venue staff.";
        }

        if (await db.CompanyMemberships.AnyAsync(m => m.UserId == userId && m.EndedAt == null))
        {
            return "A company member can't be venue staff.";
        }

        if (await db.VenueStaff.AnyAsync(s => s.VenueId == venueId && s.UserId == userId && s.IsActive))
        {
            return "This person is already on the staff of this venue.";
        }

        return null;
    }

    private Task<VenueStaff?> FindAsync(Guid venueId, Guid staffId)
    {
        return db.VenueStaff.FirstOrDefaultAsync(s => s.Id == staffId && s.VenueId == venueId && s.IsActive);
    }

    private async Task<bool> IsLastManagerAsync(Guid venueId)
    {
        var managers = await db.VenueStaff.CountAsync(s =>
            s.VenueId == venueId && s.IsActive && s.Role == VenueStaffRole.Manager);
        return managers <= 1;
    }
}
