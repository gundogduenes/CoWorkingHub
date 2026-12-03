using CoWorkingHub.Data;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Venues;

public class VenueAdminService(AppDbContext db) : IVenueAdminService
{
    private const string NotFound = "Venue not found.";
    private const int PageSize = 20;

    public async Task<AdminVenueIndexViewModel> GetListAsync(VenueStatus? status, string? query, int page)
    {
        var venues = db.Venues.AsQueryable();
        if (!string.IsNullOrWhiteSpace(query))
        {
            var text = $"%{query.Trim()}%";
            venues = venues.Where(v => EF.Functions.ILike(v.Name, text) || EF.Functions.ILike(v.City, text)
                || EF.Functions.ILike(v.District, text));
        }

        var counts = await venues
            .GroupBy(v => v.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        if (status is not null)
        {
            venues = venues.Where(v => v.Status == status);
        }

        var totalCount = await venues.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await venues
            .OrderBy(v => v.Name)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(v => new AdminVenueListItemViewModel
            {
                Id = v.Id,
                Name = v.Name,
                City = v.City,
                District = v.District,
                Status = v.Status,
                IsPublished = v.PublishedAt != null,
                SpaceCount = v.Spaces.Count(s => !s.IsDeleted),
                ManagerNames = v.Staff
                    .Where(s => s.IsActive && s.Role == VenueStaffRole.Manager)
                    .Select(s => s.User.FirstName + " " + s.User.LastName)
                    .ToList(),
                CreatedAt = v.CreatedAt
            })
            .ToListAsync();

        return new AdminVenueIndexViewModel
        {
            Status = status,
            Query = query,
            ActiveCount = counts.FirstOrDefault(c => c.Status == VenueStatus.Active)?.Count ?? 0,
            InactiveCount = counts.FirstOrDefault(c => c.Status == VenueStatus.Inactive)?.Count ?? 0,
            SuspendedCount = counts.FirstOrDefault(c => c.Status == VenueStatus.Suspended)?.Count ?? 0,
            Items = items,
            Page = page,
            TotalPages = totalPages
        };
    }

    public async Task<AdminVenueDetailsViewModel?> GetDetailsAsync(Guid venueId)
    {
        var venue = await db.Venues
            .Where(v => v.Id == venueId)
            .Select(v => new
            {
                v.Id,
                v.Name,
                v.Address,
                v.City,
                v.District,
                v.Phone,
                v.Email,
                v.PhotoUrls,
                v.Latitude,
                v.Longitude,
                v.Status,
                v.SuspensionReason,
                v.PublishedAt,
                v.CreatedAt,
                ZoneCount = v.Zones.Count,
                DeskCount = v.Spaces.Count(s => !s.IsDeleted && s.Type == SpaceType.Desk),
                MeetingRoomCount = v.Spaces.Count(s => !s.IsDeleted && s.Type == SpaceType.MeetingRoom),
                PrivateOfficeCount = v.Spaces.Count(s => !s.IsDeleted && s.Type == SpaceType.PrivateOffice)
            })
            .FirstOrDefaultAsync();

        if (venue is null)
        {
            return null;
        }

        var staff = await db.VenueStaff
            .Where(s => s.VenueId == venueId && s.IsActive)
            .OrderBy(s => s.Role)
            .ThenBy(s => s.User.FirstName)
            .ThenBy(s => s.User.LastName)
            .Select(s => new VenueStaffItemViewModel
            {
                Id = s.Id,
                FullName = s.User.FirstName + " " + s.User.LastName,
                Email = s.User.Email,
                Role = s.Role,
                CreatedAt = s.CreatedAt
            })
            .ToListAsync();

        // Same rule as the Revenue page: refunds are taken off
        var payments = await db.Payments
            .Where(p => p.VenueId == venueId && p.Status == PaymentStatus.Succeeded)
            .Select(p => new
            {
                p.CreatedAt,
                Amount = p.Type == PaymentType.Refund ? -p.Amount : p.Amount,
                Commission = p.Type == PaymentType.Refund ? -p.CommissionAmount : p.CommissionAmount
            })
            .ToListAsync();

        var today = TurkeyTime.Today;
        var monthStart = TurkeyTime.ToUtc(TurkeyTime.StartOfMonth(today), 0);
        var thisMonth = payments.Where(p => p.CreatedAt >= monthStart).ToList();

        return new AdminVenueDetailsViewModel
        {
            Id = venue.Id,
            Name = venue.Name,
            Address = venue.Address,
            City = venue.City,
            District = venue.District,
            Phone = venue.Phone,
            Email = venue.Email,
            CoverPhotoUrl = venue.PhotoUrls.FirstOrDefault(),
            Latitude = venue.Latitude,
            Longitude = venue.Longitude,
            Status = venue.Status,
            SuspensionReason = venue.SuspensionReason,
            PublishedAt = venue.PublishedAt is null ? null : TurkeyTime.ToLocal(venue.PublishedAt.Value),
            CreatedAt = TurkeyTime.ToLocal(venue.CreatedAt),
            ZoneCount = venue.ZoneCount,
            DeskCount = venue.DeskCount,
            MeetingRoomCount = venue.MeetingRoomCount,
            PrivateOfficeCount = venue.PrivateOfficeCount,
            MonthRevenue = thisMonth.Sum(p => p.Amount),
            MonthCommission = thisMonth.Sum(p => p.Commission),
            TotalRevenue = payments.Sum(p => p.Amount),
            TotalCommission = payments.Sum(p => p.Commission),
            Staff = staff
        };
    }

    public async Task<ServiceResult> SuspendAsync(Guid venueId, string reason)
    {
        var venue = await db.Venues.FirstOrDefaultAsync(v => v.Id == venueId);
        if (venue is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (venue.Status == VenueStatus.Suspended)
        {
            return ServiceResult.Fail("This venue is already suspended.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            return ServiceResult.Fail("Please write a reason.");
        }

        venue.Status = VenueStatus.Suspended;
        venue.SuspensionReason = reason.Trim();
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UnsuspendAsync(Guid venueId)
    {
        var venue = await db.Venues.FirstOrDefaultAsync(v => v.Id == venueId);
        if (venue is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (venue.Status != VenueStatus.Suspended)
        {
            return ServiceResult.Fail("This venue is not suspended.");
        }

        // The manager takes it live again
        venue.Status = VenueStatus.Inactive;
        venue.SuspensionReason = null;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> MakeManagerAsync(Guid venueId, Guid staffId)
    {
        var member = await db.VenueStaff.FirstOrDefaultAsync(s =>
            s.Id == staffId && s.VenueId == venueId && s.IsActive);
        if (member is null)
        {
            return ServiceResult.Fail("Staff member not found.");
        }

        if (member.Role == VenueStaffRole.Manager)
        {
            return ServiceResult.Fail("This person is already a manager.");
        }

        member.Role = VenueStaffRole.Manager;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }
}
