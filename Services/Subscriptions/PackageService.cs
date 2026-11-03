using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.Catalog;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Subscriptions;

public class PackageService(AppDbContext db, IVenueAccessService accessService) : IPackageService
{
    private const string NotManager = "Only the venue manager can change packages.";
    private const string NotFound = "Package not found.";

    public async Task<PackagesIndexViewModel> GetIndexAsync(Guid venueId)
    {
        var today = TurkeyTime.Today;
        var items = await db.Packages
            .Where(p => p.VenueId == venueId)
            .OrderByDescending(p => p.IsActive)
            .ThenBy(p => p.Price)
            .Select(p => new PackageListItemViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                DurationMonths = p.DurationMonths,
                Price = p.Price,
                Color = p.Color,
                MeetingRoomHoursPerMonth = p.MeetingRoomHoursPerMonth,
                PrivateOfficeHoursPerMonth = p.PrivateOfficeHoursPerMonth,
                DeskCount = p.DeskCount,
                IsActive = p.IsActive,
                ActiveSubscriptionCount = db.Subscriptions.Count(s => s.PackageId == p.Id && s.EndDate >= today
                    && (s.Status == SubscriptionStatus.Active || s.Status == SubscriptionStatus.GracePeriod
                        || s.Status == SubscriptionStatus.Scheduled))
            })
            .ToListAsync();

        return new PackagesIndexViewModel { Items = items };
    }

    public async Task<PackageFormViewModel> GetNewFormAsync(Guid venueId)
    {
        return new PackageFormViewModel { MaxDeskCount = await GetMaxDeskCountAsync(venueId) };
    }

    public async Task<PackageFormViewModel?> GetEditFormAsync(Guid venueId, Guid packageId)
    {
        var package = await db.Packages.FirstOrDefaultAsync(p => p.Id == packageId && p.VenueId == venueId);
        if (package is null)
        {
            return null;
        }

        return new PackageFormViewModel
        {
            Id = package.Id,
            Name = package.Name,
            Description = package.Description,
            DurationMonths = package.DurationMonths,
            Price = package.Price,
            Color = package.Color,
            MeetingRoomHoursPerMonth = package.MeetingRoomHoursPerMonth,
            PrivateOfficeHoursPerMonth = package.PrivateOfficeHoursPerMonth,
            DeskCount = package.DeskCount,
            MaxDeskCount = await GetMaxDeskCountAsync(venueId)
        };
    }

    // Desks of a subscription come from one zone, so the biggest zone is the limit
    public async Task<int> GetMaxDeskCountAsync(Guid venueId)
    {
        var counts = await db.Spaces
            .Where(s => s.VenueId == venueId && s.Type == SpaceType.Desk && !s.IsDeleted && s.ZoneId != null)
            .GroupBy(s => s.ZoneId)
            .Select(g => g.Count())
            .ToListAsync();

        return counts.Count == 0 ? 0 : counts.Max();
    }

    public async Task<ServiceResult> CreateAsync(Guid userId, Guid venueId, PackageFormViewModel model)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var package = new Package { VenueId = venueId };
        return await SaveAsync(package, model, isNew: true);
    }

    public async Task<ServiceResult> UpdateAsync(Guid userId, Guid venueId, Guid packageId, PackageFormViewModel model)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var package = await db.Packages.FirstOrDefaultAsync(p => p.Id == packageId && p.VenueId == venueId);
        if (package is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        // Old subscriptions keep their own copy of the package
        return await SaveAsync(package, model, isNew: false);
    }

    public async Task<ServiceResult> SetActiveAsync(Guid userId, Guid venueId, Guid packageId, bool isActive)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var package = await db.Packages.FirstOrDefaultAsync(p => p.Id == packageId && p.VenueId == venueId);
        if (package is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        package.IsActive = isActive;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<List<CatalogPackageViewModel>> GetActiveAsync(Guid venueId)
    {
        return await db.Packages
            .Where(p => p.VenueId == venueId && p.IsActive)
            .OrderBy(p => p.Price)
            .Select(p => new CatalogPackageViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                DurationMonths = p.DurationMonths,
                Price = p.Price,
                Color = p.Color,
                MeetingRoomHoursPerMonth = p.MeetingRoomHoursPerMonth,
                PrivateOfficeHoursPerMonth = p.PrivateOfficeHoursPerMonth,
                DeskCount = p.DeskCount
            })
            .ToListAsync();
    }

    private async Task<ServiceResult> SaveAsync(Package package, PackageFormViewModel model, bool isNew)
    {
        if (model.DeskCount > 0)
        {
            var maxDesks = await GetMaxDeskCountAsync(package.VenueId);
            if (model.DeskCount > maxDesks)
            {
                return ServiceResult.Fail(maxDesks == 0
                    ? "Add desks to a zone before adding a package with desks."
                    : $"A package can have at most {maxDesks} desks, the desk count of your biggest zone.");
            }
        }

        package.Name = model.Name.Trim();
        package.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        package.DurationMonths = model.DurationMonths;
        package.Price = model.Price;
        package.Color = model.Color.ToLowerInvariant();
        package.MeetingRoomHoursPerMonth = model.MeetingRoomHoursPerMonth;
        package.PrivateOfficeHoursPerMonth = model.PrivateOfficeHoursPerMonth;
        package.DeskCount = model.DeskCount;

        if (isNew)
        {
            db.Packages.Add(package);
        }

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }
}
