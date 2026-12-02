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
        var packages = await db.Packages
            .Where(p => p.VenueId == venueId)
            .OrderByDescending(p => p.IsActive)
            .ThenBy(p => p.Prices.Min(x => x.Price / x.Months))
            .Select(p => new
            {
                Item = new PackageListItemViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Color = p.Color,
                    MeetingRoomHoursPerMonth = p.MeetingRoomHoursPerMonth,
                    PrivateOfficeCount = p.PrivateOfficeCount,
                    DeskCount = p.DeskCount,
                    IsActive = p.IsActive,
                    ActiveSubscriptionCount = db.Subscriptions.Count(s => s.PackageId == p.Id && s.EndDate >= today
                        && SubscriptionStatuses.Holding.Contains(s.Status))
                },
                Prices = p.Prices.ToList()
            })
            .ToListAsync();

        foreach (var package in packages)
        {
            package.Item.Prices = PackagePrices.ToOptions(package.Prices);
        }

        return new PackagesIndexViewModel { Items = packages.Select(p => p.Item).ToList() };
    }

    public async Task<PackageFormViewModel> GetNewFormAsync(Guid venueId)
    {
        return new PackageFormViewModel
        {
            Prices = new List<PackagePriceRowViewModel> { new PackagePriceRowViewModel { Months = 1 } },
            MaxDeskCount = await GetMaxDeskCountAsync(venueId),
            MaxOfficeCount = await GetOfficeCountAsync(venueId)
        };
    }

    public async Task<PackageFormViewModel?> GetEditFormAsync(Guid venueId, Guid packageId)
    {
        var package = await db.Packages
            .Include(p => p.Prices)
            .FirstOrDefaultAsync(p => p.Id == packageId && p.VenueId == venueId);
        if (package is null)
        {
            return null;
        }

        return new PackageFormViewModel
        {
            Id = package.Id,
            Name = package.Name,
            Description = package.Description,
            Prices = package.Prices
                .OrderBy(p => p.Months)
                .Select(p => new PackagePriceRowViewModel { Months = p.Months, Price = p.Price })
                .ToList(),
            Color = package.Color,
            MeetingRoomHoursPerMonth = package.MeetingRoomHoursPerMonth,
            PrivateOfficeCount = package.PrivateOfficeCount,
            DeskCount = package.DeskCount,
            MaxDeskCount = await GetMaxDeskCountAsync(venueId),
            MaxOfficeCount = await GetOfficeCountAsync(venueId)
        };
    }

    private Task<bool> HasSpaceTypeAsync(Guid venueId, SpaceType type)
    {
        return db.Spaces.AnyAsync(s => s.VenueId == venueId && s.Type == type && !s.IsDeleted);
    }

    public Task<int> GetOfficeCountAsync(Guid venueId)
    {
        return db.Spaces.CountAsync(s => s.VenueId == venueId && s.Type == SpaceType.PrivateOffice && !s.IsDeleted);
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

        var package = await db.Packages
            .Include(p => p.Prices)
            .FirstOrDefaultAsync(p => p.Id == packageId && p.VenueId == venueId);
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
        var packages = await db.Packages
            .AsNoTracking()
            .Include(p => p.Prices)
            .Where(p => p.VenueId == venueId && p.IsActive)
            .OrderBy(p => p.Prices.Min(x => x.Price / x.Months))
            .ToListAsync();

        return packages
            .Select(p => new CatalogPackageViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Color = p.Color,
                MeetingRoomHoursPerMonth = p.MeetingRoomHoursPerMonth,
                PrivateOfficeCount = p.PrivateOfficeCount,
                DeskCount = p.DeskCount,
                Prices = PackagePrices.ToOptions(p.Prices)
            })
            .ToList();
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

        // Meeting room hours can only be sold when the venue has a meeting room
        if (model.MeetingRoomHoursPerMonth > 0 && !await HasSpaceTypeAsync(package.VenueId, SpaceType.MeetingRoom))
        {
            return ServiceResult.Fail("Add a meeting room before adding meeting room hours.");
        }

        if (model.PrivateOfficeCount > 0)
        {
            var offices = await GetOfficeCountAsync(package.VenueId);
            if (model.PrivateOfficeCount > offices)
            {
                return ServiceResult.Fail(offices == 0
                    ? "Add a private office before adding a package with private offices."
                    : $"A package can have at most {offices} private offices, the number your venue has.");
            }
        }

        package.Name = model.Name.Trim();
        package.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        SavePrices(package, model.Prices);
        package.Color = model.Color.ToLowerInvariant();
        package.MeetingRoomHoursPerMonth = model.MeetingRoomHoursPerMonth;
        package.PrivateOfficeCount = model.PrivateOfficeCount;
        package.DeskCount = model.DeskCount;

        if (isNew)
        {
            db.Packages.Add(package);
        }

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // Keeps the rows of months that stay, so their ids don't change
    private void SavePrices(Package package, List<PackagePriceRowViewModel> rows)
    {
        foreach (var price in package.Prices.ToList())
        {
            if (!rows.Any(r => r.Months == price.Months))
            {
                db.PackagePrices.Remove(price);
            }
        }

        foreach (var row in rows)
        {
            var price = package.Prices.FirstOrDefault(p => p.Months == row.Months);
            if (price is null)
            {
                db.PackagePrices.Add(new PackagePrice { PackageId = package.Id, Months = row.Months, Price = row.Price });
            }
            else
            {
                price.Price = row.Price;
            }
        }
    }
}
