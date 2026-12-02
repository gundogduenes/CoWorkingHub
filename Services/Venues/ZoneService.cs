using CoWorkingHub.Data;
using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Venues;

public class ZoneService(AppDbContext db, IVenueAccessService accessService) : IZoneService
{
    private const string NotManager = "Only the venue manager can change this.";
    private const string NotFound = "Zone not found.";

    public async Task<ServiceResult> CreateAsync(Guid userId, Guid venueId, string name)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        name = name.Trim();
        if (await NameTakenAsync(venueId, name, null))
        {
            return ServiceResult.Fail("A zone with this name already exists.");
        }

        var lastOrder = await db.Zones
            .Where(z => z.VenueId == venueId)
            .MaxAsync(z => (int?)z.SortOrder) ?? 0;

        db.Zones.Add(new Zone { VenueId = venueId, Name = name, SortOrder = lastOrder + 1 });
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RenameAsync(Guid userId, Guid venueId, Guid zoneId, string name)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var zone = await db.Zones.FirstOrDefaultAsync(z => z.Id == zoneId && z.VenueId == venueId);
        if (zone is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        name = name.Trim();
        if (await NameTakenAsync(venueId, name, zoneId))
        {
            return ServiceResult.Fail("A zone with this name already exists.");
        }

        zone.Name = name;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(Guid userId, Guid venueId, Guid zoneId)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var zone = await db.Zones.FirstOrDefaultAsync(z => z.Id == zoneId && z.VenueId == venueId);
        if (zone is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (await db.Spaces.AnyAsync(s => s.ZoneId == zoneId && !s.IsDeleted))
        {
            return ServiceResult.Fail("Move or delete the spaces in this zone first.");
        }

        // Deleted spaces keep their record but leave the zone
        await db.Spaces
            .Where(s => s.ZoneId == zoneId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.ZoneId, (Guid?)null));

        db.Zones.Remove(zone);
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> ReorderAsync(Guid userId, Guid venueId, List<Guid> ids)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var zones = await db.Zones
            .Where(z => z.VenueId == venueId)
            .OrderBy(z => z.SortOrder)
            .ThenBy(z => z.CreatedAt)
            .ToListAsync();

        // Posted zones first in the new order, any missing ones keep their place after them
        var ordered = new List<Zone>();
        foreach (var id in ids.Distinct())
        {
            var zone = zones.FirstOrDefault(z => z.Id == id);
            if (zone is not null)
            {
                ordered.Add(zone);
            }
        }

        ordered.AddRange(zones.Where(z => !ordered.Contains(z)));

        for (var i = 0; i < ordered.Count; i++)
        {
            ordered[i].SortOrder = i + 1;
        }

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    private Task<bool> NameTakenAsync(Guid venueId, string name, Guid? exceptId)
    {
        var lower = name.ToLower();
        return db.Zones.AnyAsync(z => z.VenueId == venueId && z.Id != exceptId && z.Name.ToLower() == lower);
    }
}
