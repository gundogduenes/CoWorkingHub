using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Notifications;
using CoWorkingHub.ViewModels.Companies;
using CoWorkingHub.ViewModels.CompanyPanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Companies;

public class CompanyService(AppDbContext db, INotificationService notificationService) : ICompanyService
{
    private const string NotFound = "Member not found.";
    private const string LastAdmin = "A company needs at least one admin.";

    public async Task<MyCompanyViewModel> GetMineAsync(Guid userId)
    {
        var now = DateTime.UtcNow;
        var membership = await ActiveMemberships()
            .Include(m => m.Company)
            .FirstOrDefaultAsync(m => m.UserId == userId);

        var email = await db.Users.Where(u => u.Id == userId).Select(u => u.Email).FirstAsync();
        var model = new MyCompanyViewModel
        {
            HasCompany = membership is not null,
            CompanyName = membership?.Company.Name,
            Role = membership?.Role,
            MonthlySpendingLimit = membership?.MonthlySpendingLimit,
            JoinedAt = membership is null ? null : TurkeyTime.ToLocal(membership.StartedAt),
            PendingInvitationCount = await db.Invitations.CountAsync(i => i.Email == email
                && i.Status == InvitationStatus.Pending && i.ExpiresAt > now && i.Company.ClosedAt == null)
        };

        model.CanAddCompany = membership is null && await GetBlockedReasonAsync(userId) is null;
        return model;
    }

    public async Task<ServiceResult> CreateAsync(Guid userId, CompanyFormViewModel model)
    {
        var blockedReason = await GetBlockedReasonAsync(userId);
        if (blockedReason is not null)
        {
            return ServiceResult.Fail(blockedReason);
        }

        if (await ActiveMemberships().AnyAsync(m => m.UserId == userId))
        {
            return ServiceResult.Fail("You are already in a company.");
        }

        if (await IsTaxNumberUsedAsync(model.TaxNumber, null))
        {
            return ServiceResult.Fail("A company with this tax number is already registered.");
        }

        var company = new Company { Name = model.Name.Trim(), TaxNumber = model.TaxNumber };
        db.Companies.Add(company);
        db.CompanyMemberships.Add(new CompanyMembership { Company = company, UserId = userId, Role = CompanyRole.Admin });

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> LeaveAsync(Guid userId)
    {
        var membership = await ActiveMemberships().FirstOrDefaultAsync(m => m.UserId == userId);
        if (membership is null)
        {
            return ServiceResult.Fail("You are not in a company.");
        }

        if (membership.Role == CompanyRole.Admin && await IsLastAdminAsync(membership.CompanyId))
        {
            return ServiceResult.Fail("You are the only admin. Make another member admin or close the company first.");
        }

        membership.EndedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<(Guid Id, string Name)?> GetAdminCompanyAsync(Guid userId)
    {
        var company = await ActiveMemberships()
            .Where(m => m.UserId == userId && m.Role == CompanyRole.Admin)
            .Select(m => new { m.CompanyId, m.Company.Name })
            .FirstOrDefaultAsync();

        return company is null ? null : (company.CompanyId, company.Name);
    }

    public async Task<CompanyDashboardViewModel?> GetDashboardAsync(Guid companyId)
    {
        var now = DateTime.UtcNow;
        var today = TurkeyTime.Today;
        return await db.Companies
            .Where(c => c.Id == companyId)
            .Select(c => new CompanyDashboardViewModel
            {
                Name = c.Name,
                MemberCount = c.Memberships.Count(m => m.EndedAt == null),
                AdminCount = c.Memberships.Count(m => m.EndedAt == null && m.Role == CompanyRole.Admin),
                PendingInvitationCount = c.Invitations.Count(i => i.Status == InvitationStatus.Pending && i.ExpiresAt > now),
                ActiveSubscriptionCount = c.Subscriptions.Count(s => s.EndDate >= today
                    && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.GracePeriod
                        || s.Status == SubscriptionStatus.Scheduled)),
                CreatedAt = c.CreatedAt
            })
            .FirstOrDefaultAsync();
    }

    public async Task<CompanyMembersViewModel> GetMembersAsync(Guid userId, Guid companyId)
    {
        var members = await ActiveMemberships()
            .Where(m => m.CompanyId == companyId)
            .OrderBy(m => m.Role)
            .ThenBy(m => m.User.FirstName)
            .ThenBy(m => m.User.LastName)
            .Select(m => new CompanyMemberViewModel
            {
                Id = m.Id,
                FullName = m.User.FirstName + " " + m.User.LastName,
                Email = m.User.Email,
                Role = m.Role,
                MonthlySpendingLimit = m.MonthlySpendingLimit,
                JoinedAt = m.StartedAt,
                IsMe = m.UserId == userId
            })
            .ToListAsync();

        members.ForEach(m => m.JoinedAt = TurkeyTime.ToLocal(m.JoinedAt));
        return new CompanyMembersViewModel { Items = members };
    }

    public async Task<CompanySpendingViewModel> GetSpendingAsync(Guid companyId, DateOnly? month)
    {
        var today = TurkeyTime.Today;
        var thisMonth = new DateOnly(today.Year, today.Month, 1);
        var monthStart = month is null ? thisMonth : new DateOnly(month.Value.Year, month.Value.Month, 1);
        if (monthStart > thisMonth)
        {
            monthStart = thisMonth;
        }

        var from = TurkeyTime.ToUtc(monthStart, 0);
        var to = TurkeyTime.ToUtc(monthStart.AddMonths(1), 0);

        // The spending limit counts bookings by the day they were made
        var bookings = await db.Bookings
            .Where(b => b.CompanyId == companyId && b.PaidByCompany && b.CreatedAt >= from && b.CreatedAt < to)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new
            {
                b.Id,
                b.UserId,
                b.User.FirstName,
                b.User.LastName,
                VenueName = b.Venue.Name,
                SpaceName = b.Space.Name,
                SpaceType = b.Space.Type,
                b.StartAt,
                b.TotalHours,
                b.CoveredHours,
                b.ChargedAmount,
                b.RefundedAmount,
                b.Status
            })
            .ToListAsync();

        var members = await ActiveMemberships()
            .Where(m => m.CompanyId == companyId)
            .OrderBy(m => m.User.FirstName)
            .ThenBy(m => m.User.LastName)
            .Select(m => new { m.UserId, m.User.FirstName, m.User.LastName, m.User.Email, m.MonthlySpendingLimit })
            .ToListAsync();

        var model = new CompanySpendingViewModel
        {
            Month = monthStart,
            PreviousMonth = monthStart.AddMonths(-1),
            NextMonth = monthStart < thisMonth ? monthStart.AddMonths(1) : null,
            TotalSpent = bookings.Sum(b => b.ChargedAmount - b.RefundedAmount),
            TotalCoveredHours = bookings.Where(b => b.Status != BookingStatus.Cancelled).Sum(b => b.CoveredHours),
            BookingCount = bookings.Count(b => b.Status != BookingStatus.Cancelled)
        };

        foreach (var member in members)
        {
            var own = bookings.Where(b => b.UserId == member.UserId).ToList();
            model.Members.Add(new MemberSpendingViewModel
            {
                FullName = $"{member.FirstName} {member.LastName}",
                Email = member.Email,
                MonthlySpendingLimit = member.MonthlySpendingLimit,
                Spent = own.Sum(b => b.ChargedAmount - b.RefundedAmount),
                CoveredHours = own.Where(b => b.Status != BookingStatus.Cancelled).Sum(b => b.CoveredHours),
                BookingCount = own.Count(b => b.Status != BookingStatus.Cancelled)
            });
        }

        foreach (var b in bookings)
        {
            var start = TurkeyTime.ToLocal(b.StartAt);
            model.Bookings.Add(new CompanyBookingItemViewModel
            {
                Id = b.Id,
                Date = DateOnly.FromDateTime(start),
                StartHour = start.Hour,
                EndHour = start.Hour + b.TotalHours,
                MemberName = $"{b.FirstName} {b.LastName}",
                VenueName = b.VenueName,
                SpaceName = b.SpaceName,
                SpaceType = b.SpaceType,
                TotalHours = b.TotalHours,
                CoveredHours = b.CoveredHours,
                ChargedAmount = b.ChargedAmount,
                RefundedAmount = b.RefundedAmount,
                Status = b.Status
            });
        }

        return model;
    }

    public async Task<ServiceResult> SetLimitAsync(Guid companyId, Guid membershipId, decimal? limit)
    {
        var member = await FindAsync(companyId, membershipId);
        if (member is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        member.MonthlySpendingLimit = limit;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> MakeAdminAsync(Guid companyId, Guid membershipId)
    {
        var member = await FindAsync(companyId, membershipId);
        if (member is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        member.Role = CompanyRole.Admin;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> MakeEmployeeAsync(Guid companyId, Guid membershipId)
    {
        var member = await FindAsync(companyId, membershipId);
        if (member is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (member.Role == CompanyRole.Admin && await IsLastAdminAsync(companyId))
        {
            return ServiceResult.Fail(LastAdmin);
        }

        member.Role = CompanyRole.Employee;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RemoveAsync(Guid userId, Guid companyId, Guid membershipId)
    {
        var member = await FindAsync(companyId, membershipId);
        if (member is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (member.UserId == userId)
        {
            return ServiceResult.Fail("You can't remove yourself. Use Leave company on the site.");
        }

        member.EndedAt = DateTime.UtcNow;
        var companyName = await db.Companies.Where(c => c.Id == companyId).Select(c => c.Name).FirstAsync();
        notificationService.Add(member.UserId, "Removed from company", $"You are no longer a member of {companyName}.");

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<CompanyFormViewModel?> GetSettingsAsync(Guid companyId)
    {
        return await db.Companies
            .Where(c => c.Id == companyId)
            .Select(c => new CompanyFormViewModel { Name = c.Name, TaxNumber = c.TaxNumber ?? string.Empty })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult> UpdateSettingsAsync(Guid companyId, CompanyFormViewModel model)
    {
        var company = await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId && c.ClosedAt == null);
        if (company is null)
        {
            return ServiceResult.Fail("Company not found.");
        }

        if (await IsTaxNumberUsedAsync(model.TaxNumber, companyId))
        {
            return ServiceResult.Fail("A company with this tax number is already registered.");
        }

        company.Name = model.Name.Trim();
        company.TaxNumber = model.TaxNumber;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> CloseAsync(Guid companyId)
    {
        var company = await db.Companies.FirstOrDefaultAsync(c => c.Id == companyId && c.ClosedAt == null);
        if (company is null)
        {
            return ServiceResult.Fail("Company not found.");
        }

        var now = DateTime.UtcNow;
        company.ClosedAt = now;

        var members = await db.CompanyMemberships.Where(m => m.CompanyId == companyId && m.EndedAt == null).ToListAsync();
        foreach (var member in members)
        {
            member.EndedAt = now;
            notificationService.Add(member.UserId, "Company closed", $"{company.Name} has been closed.");
        }

        await db.Invitations
            .Where(i => i.CompanyId == companyId && i.Status == InvitationStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(i => i.Status, InvitationStatus.Cancelled));

        // Subscriptions run until their end date but are not renewed
        await db.Subscriptions
            .Where(s => s.CompanyId == companyId && s.AutoRenew)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AutoRenew, false));

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // Admins and venue staff can't be in a company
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

        return null;
    }

    private IQueryable<CompanyMembership> ActiveMemberships()
    {
        return db.CompanyMemberships.Where(m => m.EndedAt == null && m.Company.ClosedAt == null);
    }

    private Task<CompanyMembership?> FindAsync(Guid companyId, Guid membershipId)
    {
        return ActiveMemberships().FirstOrDefaultAsync(m => m.Id == membershipId && m.CompanyId == companyId);
    }

    private async Task<bool> IsLastAdminAsync(Guid companyId)
    {
        return await ActiveMemberships().CountAsync(m => m.CompanyId == companyId && m.Role == CompanyRole.Admin) <= 1;
    }

    private Task<bool> IsTaxNumberUsedAsync(string taxNumber, Guid? exceptCompanyId)
    {
        return db.Companies.AnyAsync(c => c.TaxNumber == taxNumber && c.ClosedAt == null && c.Id != exceptCompanyId);
    }
}
