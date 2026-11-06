using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Email;
using CoWorkingHub.Services.Notifications;
using CoWorkingHub.ViewModels.Companies;
using CoWorkingHub.ViewModels.CompanyPanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Companies;

public class InvitationService(
    AppDbContext db,
    INotificationService notificationService,
    IEmailSender emailSender,
    ILinkService linkService) : IInvitationService
{
    private const int ValidDays = 7;
    private const string NotFound = "Invitation not found.";

    public async Task<CompanyInvitationsViewModel> GetForCompanyAsync(Guid companyId)
    {
        var now = DateTime.UtcNow;
        var items = await db.Invitations
            .Where(i => i.CompanyId == companyId)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new CompanyInvitationViewModel
            {
                Id = i.Id,
                Email = i.Email,
                MonthlySpendingLimit = i.MonthlySpendingLimit,
                Status = i.Status == InvitationStatus.Pending && i.ExpiresAt <= now ? InvitationStatus.Expired : i.Status,
                InvitedByName = i.InvitedBy.FirstName + " " + i.InvitedBy.LastName,
                CreatedAt = i.CreatedAt,
                ExpiresAt = i.ExpiresAt,
                RespondedAt = i.RespondedAt
            })
            .ToListAsync();

        foreach (var item in items)
        {
            item.CreatedAt = TurkeyTime.ToLocal(item.CreatedAt);
            item.ExpiresAt = TurkeyTime.ToLocal(item.ExpiresAt);
            item.RespondedAt = item.RespondedAt is null ? null : TurkeyTime.ToLocal(item.RespondedAt.Value);
        }

        return new CompanyInvitationsViewModel { Items = items };
    }

    public async Task<ServiceResult> InviteAsync(Guid userId, Guid companyId, InviteMemberViewModel model)
    {
        var email = EmailNormalizer.Normalize(model.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email && u.DeletedAt == null);
        if (user is null)
        {
            return ServiceResult.Fail("No account was found with this email.");
        }

        var blockedReason = await GetBlockedReasonAsync(user.Id);
        if (blockedReason is not null)
        {
            return ServiceResult.Fail(blockedReason);
        }

        var now = DateTime.UtcNow;
        if (await db.Invitations.AnyAsync(i => i.CompanyId == companyId && i.Email == email
                && i.Status == InvitationStatus.Pending && i.ExpiresAt > now))
        {
            return ServiceResult.Fail("This person already has a pending invitation.");
        }

        var company = await db.Companies.FirstAsync(c => c.Id == companyId);
        db.Invitations.Add(new Invitation
        {
            CompanyId = companyId,
            InvitedById = userId,
            Email = email,
            MonthlySpendingLimit = model.MonthlySpendingLimit,
            ExpiresAt = now.AddDays(ValidDays)
        });
        notificationService.Add(user.Id, "Company invitation", $"{company.Name} invited you to join. See My Invitations.");

        await db.SaveChangesAsync();

        var invitedByName = await db.Users.Where(u => u.Id == userId).Select(u => u.FirstName + " " + u.LastName).FirstAsync();
        await emailSender.SendAsync(email, $"Invitation from {company.Name}",
            EmailTemplates.CompanyInvitation(company.Name, invitedByName, linkService.Action("Index", "Invitations")));

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> CancelAsync(Guid companyId, Guid invitationId)
    {
        var invitation = await db.Invitations.FirstOrDefaultAsync(i => i.Id == invitationId && i.CompanyId == companyId);
        if (invitation is null || invitation.Status != InvitationStatus.Pending)
        {
            return ServiceResult.Fail("Only pending invitations can be cancelled.");
        }

        invitation.Status = InvitationStatus.Cancelled;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<MyInvitationsViewModel> GetMineAsync(Guid userId)
    {
        var now = DateTime.UtcNow;
        var email = await db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstAsync();

        var items = await db.Invitations
            .Where(i => i.Email == email && i.Status == InvitationStatus.Pending && i.ExpiresAt > now
                && i.Company.ClosedAt == null)
            .OrderByDescending(i => i.CreatedAt)
            .Select(i => new MyInvitationItemViewModel
            {
                Id = i.Id,
                CompanyName = i.Company.Name,
                InvitedByName = i.InvitedBy.FirstName + " " + i.InvitedBy.LastName,
                MonthlySpendingLimit = i.MonthlySpendingLimit,
                CreatedAt = i.CreatedAt,
                ExpiresAt = i.ExpiresAt
            })
            .ToListAsync();

        foreach (var item in items)
        {
            item.CreatedAt = TurkeyTime.ToLocal(item.CreatedAt);
            item.ExpiresAt = TurkeyTime.ToLocal(item.ExpiresAt);
        }

        return new MyInvitationsViewModel { Items = items };
    }

    public async Task<ServiceResult> AcceptAsync(Guid userId, Guid invitationId)
    {
        var invitation = await FindMineAsync(userId, invitationId);
        if (invitation is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        var blockedReason = await GetBlockedReasonAsync(userId);
        if (blockedReason is not null)
        {
            return ServiceResult.Fail(blockedReason);
        }

        var now = DateTime.UtcNow;
        invitation.Status = InvitationStatus.Accepted;
        invitation.RespondedAt = now;

        db.CompanyMemberships.Add(new CompanyMembership
        {
            CompanyId = invitation.CompanyId,
            UserId = userId,
            Role = CompanyRole.Employee,
            MonthlySpendingLimit = invitation.MonthlySpendingLimit
        });

        var userName = await db.Users.Where(u => u.Id == userId).Select(u => u.FirstName + " " + u.LastName).FirstAsync();
        var adminIds = await db.CompanyMemberships
            .Where(m => m.CompanyId == invitation.CompanyId && m.EndedAt == null && m.Role == CompanyRole.Admin)
            .Select(m => m.UserId)
            .ToListAsync();
        foreach (var adminId in adminIds)
        {
            notificationService.Add(adminId, "Invitation accepted", $"{userName} joined {invitation.Company.Name}.");
        }

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RejectAsync(Guid userId, Guid invitationId)
    {
        var invitation = await FindMineAsync(userId, invitationId);
        if (invitation is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        invitation.Status = InvitationStatus.Rejected;
        invitation.RespondedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    // A pending, valid invitation sent to the user's email
    private async Task<Invitation?> FindMineAsync(Guid userId, Guid invitationId)
    {
        var now = DateTime.UtcNow;
        var email = await db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstAsync();

        return await db.Invitations
            .Include(i => i.Company)
            .FirstOrDefaultAsync(i => i.Id == invitationId && i.Email == email
                && i.Status == InvitationStatus.Pending && i.ExpiresAt > now && i.Company.ClosedAt == null);
    }

    // One company at a time; admins and venue staff can't join
    private async Task<string?> GetBlockedReasonAsync(Guid userId)
    {
        if (await db.Users.AnyAsync(u => u.Id == userId && u.IsSystemAdmin))
        {
            return "An admin account can't be in a company.";
        }

        if (await db.VenueStaff.AnyAsync(s => s.UserId == userId && s.IsActive))
        {
            return "Venue staff can't be in a company.";
        }

        if (await db.CompanyMemberships.AnyAsync(m => m.UserId == userId && m.EndedAt == null && m.Company.ClosedAt == null))
        {
            return "This person is already in a company.";
        }

        return null;
    }
}
