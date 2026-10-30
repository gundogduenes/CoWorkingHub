using CoWorkingHub.Data;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.Admin;
using CoWorkingHub.ViewModels.CompanyPanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Companies;

public class CompanyAdminService(AppDbContext db) : ICompanyAdminService
{
    public async Task<AdminCompanyIndexViewModel> GetListAsync(string? status, string? query)
    {
        var companies = db.Companies.AsQueryable();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var text = $"%{query.Trim()}%";
            companies = companies.Where(c => EF.Functions.ILike(c.Name, text) || EF.Functions.ILike(c.TaxNumber!, text));
        }

        var model = new AdminCompanyIndexViewModel
        {
            Status = status is "active" or "closed" ? status : null,
            Query = query,
            ActiveCount = await companies.CountAsync(c => c.ClosedAt == null),
            ClosedCount = await companies.CountAsync(c => c.ClosedAt != null)
        };

        if (model.Status == "active")
        {
            companies = companies.Where(c => c.ClosedAt == null);
        }
        else if (model.Status == "closed")
        {
            companies = companies.Where(c => c.ClosedAt != null);
        }

        model.Items = await companies
            .OrderBy(c => c.Name)
            .Select(c => new AdminCompanyListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                TaxNumber = c.TaxNumber,
                MemberCount = c.Memberships.Count(m => m.EndedAt == null),
                AdminNames = c.Memberships
                    .Where(m => m.EndedAt == null && m.Role == CompanyRole.Admin)
                    .Select(m => m.User.FirstName + " " + m.User.LastName)
                    .ToList(),
                CreatedAt = c.CreatedAt,
                ClosedAt = c.ClosedAt
            })
            .ToListAsync();

        return model;
    }

    public async Task<AdminCompanyDetailsViewModel?> GetDetailsAsync(Guid companyId)
    {
        var now = DateTime.UtcNow;
        var model = await db.Companies
            .Where(c => c.Id == companyId)
            .Select(c => new AdminCompanyDetailsViewModel
            {
                Id = c.Id,
                Name = c.Name,
                TaxNumber = c.TaxNumber,
                CreatedAt = c.CreatedAt,
                ClosedAt = c.ClosedAt,
                PendingInvitationCount = c.Invitations.Count(i => i.Status == InvitationStatus.Pending && i.ExpiresAt > now),
                Members = c.Memberships
                    .Where(m => m.EndedAt == null)
                    .OrderBy(m => m.Role)
                    .Select(m => new CompanyMemberViewModel
                    {
                        Id = m.Id,
                        FullName = m.User.FirstName + " " + m.User.LastName,
                        Email = m.User.Email,
                        Role = m.Role,
                        MonthlySpendingLimit = m.MonthlySpendingLimit,
                        JoinedAt = m.StartedAt
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        model?.Members.ForEach(m => m.JoinedAt = TurkeyTime.ToLocal(m.JoinedAt));
        return model;
    }
}
