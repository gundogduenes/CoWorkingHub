using CoWorkingHub.Data;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.ViewModels.Admin;
using CoWorkingHub.ViewModels.CompanyPanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Companies;

public class CompanyAdminService(AppDbContext db) : ICompanyAdminService
{
    private const int PageSize = 20;

    public async Task<AdminCompanyIndexViewModel> GetListAsync(string? status, string? query, int page)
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

        var totalCount = await companies.CountAsync();
        model.TotalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        model.Page = Math.Clamp(page, 1, model.TotalPages);

        model.Items = await companies
            .OrderBy(c => c.Name)
            .Skip((model.Page - 1) * PageSize)
            .Take(PageSize)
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

        if (model is null)
        {
            return null;
        }

        model.Members.ForEach(m => m.JoinedAt = TurkeyTime.ToLocal(m.JoinedAt));
        model.CreatedAt = TurkeyTime.ToLocal(model.CreatedAt);
        model.ClosedAt = model.ClosedAt is null ? null : TurkeyTime.ToLocal(model.ClosedAt.Value);

        var today = TurkeyTime.Today;
        model.Packages = await db.Subscriptions
            .Where(s => s.CompanyId == companyId)
            .OrderByDescending(s => s.StartDate)
            .ThenByDescending(s => s.CreatedAt)
            .Select(s => new AdminCompanyPackageItemViewModel
            {
                VenueId = s.VenueId,
                VenueName = s.Venue.Name,
                PackageName = s.PackageName,
                StartDate = s.StartDate,
                EndDate = s.EndDate,
                Status = s.Status
            })
            .ToListAsync();

        model.ActivePackageCount = await db.Subscriptions
            .CountAsync(s => s.CompanyId == companyId && s.StartDate <= today && s.EndDate >= today
                && SubscriptionStatuses.Running.Contains(s.Status));

        model.BookingCount = await db.Bookings
            .CountAsync(b => b.CompanyId == companyId && b.PaidByCompany && b.Status != BookingStatus.Cancelled);

        // Subscriptions and company bookings, refunds taken off (same rule as the Revenue page)
        var payments = await db.Payments
            .Where(p => p.CompanyId == companyId && p.Status == PaymentStatus.Succeeded)
            .Select(p => new
            {
                p.CreatedAt,
                Amount = p.Type == PaymentType.Refund ? -p.Amount : p.Amount,
                Commission = p.Type == PaymentType.Refund ? -p.CommissionAmount : p.CommissionAmount
            })
            .ToListAsync();

        var monthStart = TurkeyTime.ToUtc(TurkeyTime.StartOfMonth(today), 0);
        var thisMonth = payments.Where(p => p.CreatedAt >= monthStart).ToList();
        model.MonthSpending = thisMonth.Sum(p => p.Amount);
        model.MonthCommission = thisMonth.Sum(p => p.Commission);
        model.TotalSpending = payments.Sum(p => p.Amount);
        model.TotalCommission = payments.Sum(p => p.Commission);

        return model;
    }
}
