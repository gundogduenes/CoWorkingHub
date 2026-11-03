using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Files;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Venues;

public class SpaceService(
    AppDbContext db,
    IVenueAccessService accessService,
    IPhotoStorage photoStorage,
    IDeskAllocationService deskService) : ISpaceService
{
    public const int MaxPhotos = 10;

    private const string NotManager = "Only the venue manager can change this.";
    private const string NotFound = "Space not found.";
    private const string DeskReserved = "This desk is reserved for a company. Change the desk on the Subscribers page first.";

    public async Task<SpacesIndexViewModel> GetIndexAsync(Guid venueId, bool isManager)
    {
        var zones = await db.Zones
            .Where(z => z.VenueId == venueId)
            .OrderBy(z => z.SortOrder)
            .ThenBy(z => z.CreatedAt)
            .Select(z => new { z.Id, z.Name })
            .ToListAsync();

        var spaces = await db.Spaces
            .Where(s => s.VenueId == venueId && !s.IsDeleted)
            .OrderBy(s => s.PositionIndex)
            .ThenBy(s => s.CreatedAt)
            .ToListAsync();

        // Shown when a space goes into maintenance; these bookings stay valid
        var now = DateTime.UtcNow;
        var upcoming = await db.Bookings
            .Where(b => b.VenueId == venueId && b.Status == BookingStatus.Confirmed && b.EndAt > now)
            .GroupBy(b => b.SpaceId)
            .Select(g => new { SpaceId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.SpaceId, x => x.Count);

        SpaceListItemViewModel ToItem(Space space)
        {
            var item = ToListItem(space);
            item.UpcomingBookingCount = upcoming.GetValueOrDefault(space.Id);
            return item;
        }

        var groups = zones
            .Select(z => new ZoneGroupViewModel
            {
                Id = z.Id,
                Name = z.Name,
                Spaces = spaces.Where(s => s.ZoneId == z.Id).Select(ToItem).ToList()
            })
            .ToList();

        var withoutZone = spaces.Where(s => s.ZoneId is null).Select(ToItem).ToList();
        if (withoutZone.Count > 0)
        {
            groups.Add(new ZoneGroupViewModel { Name = "No zone", Spaces = withoutZone });
        }

        return new SpacesIndexViewModel { IsManager = isManager, Zones = groups };
    }

    public async Task<SpaceFormViewModel> GetNewFormAsync(Guid venueId, Guid? zoneId)
    {
        var options = await GetZoneOptionsAsync(venueId);

        return new SpaceFormViewModel
        {
            ZoneId = options.Any(o => o.Id == zoneId) ? zoneId : null,
            ZoneOptions = options
        };
    }

    public async Task<SpaceFormViewModel?> GetEditFormAsync(Guid venueId, Guid spaceId)
    {
        var space = await FindAsync(venueId, spaceId);
        if (space is null)
        {
            return null;
        }

        return new SpaceFormViewModel
        {
            Id = space.Id,
            Name = space.Name,
            Type = space.Type,
            ZoneId = space.ZoneId,
            Capacity = space.Capacity,
            HourlyPrice = space.HourlyPrice,
            Access = space.Access,
            MinBookingHours = space.MinBookingHours,
            MaxBookingHours = space.MaxBookingHours,
            Description = space.Description,
            PhotoUrls = space.PhotoUrls,
            CoverPhotoUrl = space.PhotoUrls.FirstOrDefault(),
            ZoneOptions = await GetZoneOptionsAsync(venueId)
        };
    }

    public Task<List<ZoneOptionViewModel>> GetZoneOptionsAsync(Guid venueId)
    {
        return db.Zones
            .Where(z => z.VenueId == venueId)
            .OrderBy(z => z.SortOrder)
            .ThenBy(z => z.CreatedAt)
            .Select(z => new ZoneOptionViewModel { Id = z.Id, Name = z.Name })
            .ToListAsync();
    }

    public async Task<List<string>> GetPhotoUrlsAsync(Guid venueId, Guid spaceId)
    {
        var space = await FindAsync(venueId, spaceId);
        return space?.PhotoUrls ?? new List<string>();
    }

    public async Task<ServiceResult> CreateAsync(Guid userId, Guid venueId, SpaceFormViewModel model)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var space = new Space { VenueId = venueId };
        var lastPosition = await db.Spaces
            .Where(s => s.VenueId == venueId)
            .MaxAsync(s => (int?)s.PositionIndex) ?? 0;
        space.PositionIndex = lastPosition + 1;

        return await SaveAsync(space, model, isNew: true);
    }

    public async Task<ServiceResult> UpdateAsync(Guid userId, Guid venueId, Guid spaceId, SpaceFormViewModel model)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var space = await FindAsync(venueId, spaceId);
        if (space is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        return await SaveAsync(space, model, isNew: false);
    }

    public async Task<ServiceResult> DeleteAsync(Guid userId, Guid venueId, Guid spaceId)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var space = await FindAsync(venueId, spaceId);
        if (space is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        if (space.Type == SpaceType.Desk && await deskService.HasReservationAsync(space.Id))
        {
            return ServiceResult.Fail(DeskReserved);
        }

        // Kept in the database for past bookings
        space.IsDeleted = true;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> SetMaintenanceAsync(Guid venueId, Guid spaceId, string note)
    {
        var space = await FindAsync(venueId, spaceId);
        if (space is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        space.Status = SpaceStatus.Maintenance;
        space.StatusNote = note.Trim();
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> EndMaintenanceAsync(Guid venueId, Guid spaceId)
    {
        var space = await FindAsync(venueId, spaceId);
        if (space is null)
        {
            return ServiceResult.Fail(NotFound);
        }

        space.Status = SpaceStatus.Active;
        space.StatusNote = null;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    private async Task<ServiceResult> SaveAsync(Space space, SpaceFormViewModel model, bool isNew)
    {
        if (!Enum.IsDefined(model.Type) || !Enum.IsDefined(model.Access))
        {
            return ServiceResult.Fail("Please choose a type and who can book from the list.");
        }

        if (model.ZoneId is not null &&
            !await db.Zones.AnyAsync(z => z.Id == model.ZoneId && z.VenueId == space.VenueId))
        {
            return ServiceResult.Fail("Please choose a zone from the list.");
        }

        if (!isNew && space.Type == SpaceType.Desk && model.Type != SpaceType.Desk
            && await deskService.HasReservationAsync(space.Id))
        {
            return ServiceResult.Fail(DeskReserved);
        }

        if (model.MaxBookingHours is not null && model.MaxBookingHours < model.MinBookingHours)
        {
            return ServiceResult.Fail("Maximum booking hours can't be less than the minimum.");
        }

        var removedPhotos = space.PhotoUrls.Intersect(model.RemovePhotoUrls).ToList();
        var keptPhotos = space.PhotoUrls.Except(removedPhotos).ToList();

        if (model.CoverPhotoUrl is not null && removedPhotos.Contains(model.CoverPhotoUrl))
        {
            return ServiceResult.Fail("The cover photo can't be removed. Choose another cover first.");
        }

        // The cover is the first photo
        if (model.CoverPhotoUrl is not null && keptPhotos.Remove(model.CoverPhotoUrl))
        {
            keptPhotos.Insert(0, model.CoverPhotoUrl);
        }

        if (keptPhotos.Count + model.NewPhotos.Count > MaxPhotos)
        {
            return ServiceResult.Fail($"You can add at most {MaxPhotos} photos.");
        }

        foreach (var photo in model.NewPhotos)
        {
            var photoError = photoStorage.Validate(photo);
            if (photoError is not null)
            {
                return ServiceResult.Fail(photoError);
            }
        }

        var newPhotos = new List<string>();
        try
        {
            foreach (var photo in model.NewPhotos)
            {
                newPhotos.Add(await photoStorage.SaveAsync(photo, $"venues/{space.VenueId}/spaces/{space.Id}"));
            }

            space.Name = model.Name.Trim();
            space.Type = model.Type;
            space.ZoneId = model.ZoneId;
            space.Capacity = model.Type == SpaceType.Desk ? 1 : model.Capacity;
            space.HourlyPrice = model.HourlyPrice;
            space.Access = model.Access;
            space.MinBookingHours = model.MinBookingHours;
            space.MaxBookingHours = model.MaxBookingHours;
            space.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            space.PhotoUrls = keptPhotos.Concat(newPhotos).ToList();

            if (isNew)
            {
                db.Spaces.Add(space);
            }

            await db.SaveChangesAsync();
        }
        catch
        {
            foreach (var url in newPhotos)
            {
                photoStorage.Delete(url);
            }

            throw;
        }

        foreach (var url in removedPhotos)
        {
            photoStorage.Delete(url);
        }

        return ServiceResult.Success();
    }

    private Task<Space?> FindAsync(Guid venueId, Guid spaceId)
    {
        return db.Spaces.FirstOrDefaultAsync(s => s.Id == spaceId && s.VenueId == venueId && !s.IsDeleted);
    }

    private static SpaceListItemViewModel ToListItem(Space space) => new()
    {
        Id = space.Id,
        Name = space.Name,
        Type = space.Type,
        Capacity = space.Capacity,
        HourlyPrice = space.HourlyPrice,
        Access = space.Access,
        Status = space.Status,
        StatusNote = space.StatusNote,
        CoverPhotoUrl = space.PhotoUrls.FirstOrDefault(),
        MinBookingHours = space.MinBookingHours,
        MaxBookingHours = space.MaxBookingHours
    };
}
