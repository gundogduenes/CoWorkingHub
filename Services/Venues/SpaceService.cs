using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Bookings;
using CoWorkingHub.Services.Files;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Venues;

public class SpaceService(
    AppDbContext db,
    IVenueAccessService accessService,
    IPhotoStorage photoStorage,
    IDeskAllocationService deskService,
    IVenueBookingService venueBookingService) : ISpaceService
{
    public const int MaxPhotos = 10;

    private const string NotManager = "Only the venue manager can change this.";
    private const string NotFound = "Space not found.";
    private const string DeskReserved = "This desk is reserved for a company. Change the desk on the Subscribers page first.";
    private const string OfficeReserved = "This office is rented by a company. Change the office on the Subscribers page first.";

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

        // Shown when a space goes into maintenance (the bookings stay valid) or is deleted (they are moved)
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
            MonthlyPrice = space.MonthlyPrice,
            Access = space.Access,
            MinBookingHours = space.MinBookingHours,
            MaxBookingHours = space.MaxBookingHours,
            Description = space.Description,
            PhotoUrls = space.PhotoUrls,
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

        var error = await ValidateAsync(venueId, model);
        if (error is not null)
        {
            return ServiceResult.Fail(error);
        }

        if (model.NewPhotos.Count > MaxPhotos)
        {
            return ServiceResult.Fail($"You can add at most {MaxPhotos} photos.");
        }

        // Rooms and offices are different from each other, so only desks are added in bulk
        if (model.Quantity > 1 && model.Type != SpaceType.Desk)
        {
            return ServiceResult.Fail("Only desks can be added more than one at a time.");
        }

        // One name, or numbered names like Desk 101, Desk 102
        var name = model.Name.Trim();
        var names = new List<string>();
        if (model.Quantity == 1)
        {
            names.Add(name);
        }
        else
        {
            for (var i = 0; i < model.Quantity; i++)
            {
                names.Add($"{name} {model.StartNumber + i}");
            }

            if (names.Any(n => n.Length > 100))
            {
                return ServiceResult.Fail("Space name can be at most 100 characters long.");
            }
        }

        var nameError = await GetNameErrorAsync(venueId, names, null);
        if (nameError is not null)
        {
            return ServiceResult.Fail(nameError);
        }

        var lastPosition = await db.Spaces
            .Where(s => s.VenueId == venueId)
            .MaxAsync(s => (int?)s.PositionIndex) ?? 0;

        // The first space saves the photos, the others get their own copy
        var savedPhotos = new List<string>();
        var firstPhotos = new List<string>();
        try
        {
            foreach (var spaceName in names)
            {
                lastPosition++;
                var space = new Space { VenueId = venueId, Name = spaceName, PositionIndex = lastPosition };
                SetFields(space, model);

                if (firstPhotos.Count == 0)
                {
                    foreach (var photo in model.NewPhotos)
                    {
                        var url = await photoStorage.SaveAsync(photo, $"venues/{venueId}/spaces/{space.Id}");
                        savedPhotos.Add(url);
                        firstPhotos.Add(url);
                    }
                    space.PhotoUrls.AddRange(firstPhotos);
                }
                else
                {
                    foreach (var firstUrl in firstPhotos)
                    {
                        var url = photoStorage.Copy(firstUrl, $"venues/{venueId}/spaces/{space.Id}");
                        savedPhotos.Add(url);
                        space.PhotoUrls.Add(url);
                    }
                }

                db.Spaces.Add(space);
            }

            await db.SaveChangesAsync();
        }
        catch
        {
            foreach (var url in savedPhotos)
            {
                photoStorage.Delete(url);
            }

            throw;
        }

        return ServiceResult.Success();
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

        // The type can't be changed after the space is added
        model.Type = space.Type;

        return await SaveAsync(space, model);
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

        await using var transaction = await db.Database.BeginTransactionAsync();

        // The venue's spaces are locked, so the new spaces can't be booked at the same time
        await db.Database.ExecuteSqlAsync($"SELECT 1 FROM \"Spaces\" WHERE \"VenueId\" = {venueId} FOR UPDATE");

        if (space.Type != SpaceType.MeetingRoom && await deskService.HasReservationAsync(space.Id))
        {
            return ServiceResult.Fail(space.Type == SpaceType.Desk ? DeskReserved : OfficeReserved);
        }

        var moved = await venueBookingService.MoveAllAsync(space.Id, userId);
        if (!moved.Succeeded)
        {
            return moved;
        }

        // Kept in the database for past bookings
        space.IsDeleted = true;
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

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

    private async Task<string?> ValidateAsync(Guid venueId, SpaceFormViewModel model)
    {
        if (!Enum.IsDefined(model.Type) || !Enum.IsDefined(model.Access))
        {
            return "Please choose a type and who can book from the list.";
        }

        if (model.Type != SpaceType.PrivateOffice && (model.HourlyPrice is null || model.HourlyPrice < 0.01m))
        {
            return "Hourly price must be between 0.01 and 100000.";
        }

        if (model.Type == SpaceType.PrivateOffice && (model.MonthlyPrice is null || model.MonthlyPrice < 1))
        {
            return "Monthly price must be between 1 and 1000000.";
        }

        if (model.ZoneId is not null &&
            !await db.Zones.AnyAsync(z => z.Id == model.ZoneId && z.VenueId == venueId))
        {
            return "Please choose a zone from the list.";
        }

        if (model.MaxBookingHours is not null && model.MaxBookingHours < model.MinBookingHours)
        {
            return "Maximum booking hours can't be less than the minimum.";
        }

        foreach (var photo in model.NewPhotos)
        {
            var photoError = photoStorage.Validate(photo);
            if (photoError is not null)
            {
                return photoError;
            }
        }

        return null;
    }

    // exceptId: the space being edited
    private async Task<string?> GetNameErrorAsync(Guid venueId, List<string> names, Guid? exceptId)
    {
        var takenName = await db.Spaces
            .Where(s => s.VenueId == venueId && !s.IsDeleted && s.Id != exceptId && names.Contains(s.Name))
            .Select(s => s.Name)
            .FirstOrDefaultAsync();

        return takenName is null ? null : $"A space named \"{takenName}\" already exists.";
    }

    private static void SetFields(Space space, SpaceFormViewModel model)
    {
        space.Type = model.Type;
        space.ZoneId = model.ZoneId;
        space.Capacity = model.Type == SpaceType.Desk ? 1 : model.Capacity;
        space.HourlyPrice = model.HourlyPrice ?? 0;
        space.Access = model.Access;
        space.MinBookingHours = model.MinBookingHours;
        space.MaxBookingHours = model.MaxBookingHours;

        space.MonthlyPrice = null;

        // A private office is rented by the month, not booked by the hour
        if (model.Type == SpaceType.PrivateOffice)
        {
            space.MonthlyPrice = model.MonthlyPrice;
            space.HourlyPrice = 0;
            space.Access = CustomerAccess.Everyone;
            space.MinBookingHours = 1;
            space.MaxBookingHours = null;
        }
        space.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
    }

    private async Task<ServiceResult> SaveAsync(Space space, SpaceFormViewModel model)
    {
        var name = model.Name.Trim();
        var error = await ValidateAsync(space.VenueId, model) ?? await GetNameErrorAsync(space.VenueId, [name], space.Id);
        if (error is not null)
        {
            return ServiceResult.Fail(error);
        }

        var removedPhotos = space.PhotoUrls.Intersect(model.RemovePhotoUrls).ToList();
        var keptPhotos = space.PhotoUrls.Except(removedPhotos).ToList();

        // New order from drag and drop; the first photo is the cover, unknown URLs are ignored
        if (model.PhotoOrder.Count > 0)
        {
            keptPhotos = model.PhotoOrder.Where(keptPhotos.Contains)
                .Concat(keptPhotos.Except(model.PhotoOrder))
                .Distinct()
                .ToList();
        }

        if (keptPhotos.Count + model.NewPhotos.Count > MaxPhotos)
        {
            return ServiceResult.Fail($"You can add at most {MaxPhotos} photos.");
        }

        var newPhotos = new List<string>();
        try
        {
            foreach (var photo in model.NewPhotos)
            {
                newPhotos.Add(await photoStorage.SaveAsync(photo, $"venues/{space.VenueId}/spaces/{space.Id}"));
            }

            space.Name = name;
            SetFields(space, model);
            space.PhotoUrls = keptPhotos.Concat(newPhotos).ToList();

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
        MonthlyPrice = space.MonthlyPrice,
        Access = space.Access,
        Status = space.Status,
        StatusNote = space.StatusNote,
        CoverPhotoUrl = space.PhotoUrls.FirstOrDefault(),
        MinBookingHours = space.MinBookingHours,
        MaxBookingHours = space.MaxBookingHours
    };
}
