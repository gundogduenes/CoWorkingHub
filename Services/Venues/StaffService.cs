using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Venues;

public class StaffService(AppDbContext db, IVenueAccessService accessService) : IStaffService
{
    private const string NotManager = "Only a venue manager can change this.";
    private const string NotFound = "Staff member not found.";
    private const string LastManager = "A venue needs at least one manager.";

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

        return new StaffIndexViewModel
        {
            IsManager = isManager,
            ManagerCount = members.Count(m => m.Role == VenueStaffRole.Manager),
            Members = members
        };
    }

    public async Task<ServiceResult> AddAsync(Guid userId, Guid venueId, string email)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var normalized = EmailNormalizer.Normalize(email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == normalized && u.DeletedAt == null);
        if (user is null)
        {
            return ServiceResult.Fail("No account was found with this email.");
        }

        if (user.IsSystemAdmin)
        {
            return ServiceResult.Fail("An admin account can't be added as staff.");
        }

        // A user can't be venue staff and a company member at the same time
        if (await db.CompanyMemberships.AnyAsync(m => m.UserId == user.Id && m.EndedAt == null))
        {
            return ServiceResult.Fail("This person is a company member and can't be added as staff.");
        }

        var record = await db.VenueStaff.FirstOrDefaultAsync(s => s.VenueId == venueId && s.UserId == user.Id);
        if (record is { IsActive: true })
        {
            return ServiceResult.Fail("This person is already on your staff.");
        }

        if (record is null)
        {
            db.VenueStaff.Add(new VenueStaff { VenueId = venueId, UserId = user.Id, Role = VenueStaffRole.Staff });
        }
        else
        {
            record.IsActive = true;
            record.Role = VenueStaffRole.Staff;
        }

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
