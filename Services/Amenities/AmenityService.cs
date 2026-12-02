using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.ViewModels.Admin;
using CoWorkingHub.ViewModels.Catalog;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Amenities;

public class AmenityService(AppDbContext db) : IAmenityService
{
    public async Task<List<AmenityViewModel>> GetActiveAsync()
    {
        return await db.Amenities
            .Where(a => a.IsActive)
            .OrderBy(a => a.Name)
            .Select(a => new AmenityViewModel
            {
                Id = a.Id,
                Name = a.Name,
                Icon = a.Icon
            })
            .ToListAsync();
    }

    public async Task<List<Amenity>?> GetChosenAsync(List<Guid> ids)
    {
        ids = ids.Distinct().ToList();
        var amenities = await db.Amenities
            .Where(a => a.IsActive && ids.Contains(a.Id))
            .ToListAsync();

        return amenities.Count == ids.Count ? amenities : null;
    }

    public async Task<AmenitiesIndexViewModel> GetIndexAsync()
    {
        var items = await db.Amenities
            .OrderByDescending(a => a.IsActive)
            .ThenBy(a => a.Name)
            .Select(a => new AmenityListItemViewModel
            {
                Id = a.Id,
                Name = a.Name,
                Icon = a.Icon,
                IsActive = a.IsActive,
                VenueCount = db.Venues.Count(v => v.Amenities.Any(x => x.Id == a.Id))
            })
            .ToListAsync();

        return new AmenitiesIndexViewModel { Items = items };
    }

    public async Task<AmenityFormViewModel?> GetEditFormAsync(Guid id)
    {
        return await db.Amenities
            .Where(a => a.Id == id)
            .Select(a => new AmenityFormViewModel
            {
                Id = a.Id,
                Name = a.Name,
                Icon = a.Icon
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult> CreateAsync(AmenityFormViewModel model)
    {
        var error = await ValidateAsync(null, model);
        if (error is not null)
        {
            return ServiceResult.Fail(error);
        }

        db.Amenities.Add(new Amenity
        {
            Name = model.Name.Trim(),
            Icon = model.Icon
        });
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(Guid id, AmenityFormViewModel model)
    {
        var amenity = await db.Amenities.FirstOrDefaultAsync(a => a.Id == id);
        if (amenity is null)
        {
            return ServiceResult.Fail("Amenity not found.");
        }

        var error = await ValidateAsync(id, model);
        if (error is not null)
        {
            return ServiceResult.Fail(error);
        }

        amenity.Name = model.Name.Trim();
        amenity.Icon = model.Icon;
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetActiveAsync(Guid id, bool isActive)
    {
        var amenity = await db.Amenities.FirstOrDefaultAsync(a => a.Id == id);
        if (amenity is null)
        {
            return ServiceResult.Fail("Amenity not found.");
        }

        amenity.IsActive = isActive;
        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    // Icon must be in the list; the name must not be used by another amenity
    private async Task<string?> ValidateAsync(Guid? id, AmenityFormViewModel model)
    {
        if (!AmenityIcons.All.Contains(model.Icon))
        {
            return "Please choose an icon from the list.";
        }

        var name = model.Name.Trim();
        var nameTaken = await db.Amenities.AnyAsync(a => a.Id != id && a.Name.ToLower() == name.ToLower());
        if (nameTaken)
        {
            return "An amenity with this name already exists.";
        }

        return null;
    }
}
