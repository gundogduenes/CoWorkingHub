using System.Globalization;
using System.Text.Json;
using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.Catalog;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Catalog;

public class CatalogService(AppDbContext db, IVenueSettingsService settingsService, IPackageService packageService) : ICatalogService
{
    public const int PageSize = 12;

    private static readonly StringComparer TurkishOrder = StringComparer.Create(new CultureInfo("tr-TR"), true);

    public async Task<List<string>> GetCitiesAsync()
    {
        var cities = await LiveVenues()
            .Select(v => v.City)
            .Distinct()
            .ToListAsync();

        return cities.Order(TurkishOrder).ToList();
    }

    public async Task<VenueIndexViewModel> SearchAsync(VenueSearchViewModel search)
    {
        var query = LiveVenues();

        // Amenities are a JSON array; jsonb @> checks that all chosen ones are in it
        search.Amenities = search.Amenities.Where(a => VenueAmenities.All.Contains(a)).Distinct().ToList();
        if (search.Amenities.Count > 0)
        {
            var amenities = JsonSerializer.Serialize(search.Amenities);
            var withAmenities = db.Venues.FromSql($"SELECT * FROM \"Venues\" WHERE \"Amenities\"::jsonb @> {amenities}::jsonb");
            query = query.Where(v => withAmenities.Any(w => w.Id == v.Id));
        }

        if (!string.IsNullOrWhiteSpace(search.Query))
        {
            var text = $"%{search.Query.Trim()}%";
            query = query.Where(v => EF.Functions.ILike(v.Name, text) || EF.Functions.ILike(v.District, text));
        }

        if (!string.IsNullOrWhiteSpace(search.City))
        {
            query = query.Where(v => v.City == search.City);
        }

        if (!string.IsNullOrWhiteSpace(search.City) && !string.IsNullOrWhiteSpace(search.District))
        {
            query = query.Where(v => v.District == search.District);
        }

        // Past dates are ignored
        if (search.Date is not null && search.Date < Today())
        {
            search.Date = null;
        }

        if (search.Date is not null)
        {
            var day = search.Date.Value.DayOfWeek;
            query = query.Where(v => v.WorkingHours.Any(w => w.DayOfWeek == day && !w.IsClosed));
        }

        // Spaces that match the type and people filters
        var type = search.Type;
        var people = search.People is > 0 ? search.People.Value : 1;
        query = query.Where(v => v.Spaces.Any(s => !s.IsDeleted && s.Status == SpaceStatus.Active
            && (type == null || s.Type == type) && s.Capacity >= people));

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        var page = Math.Clamp(search.Page, 1, totalPages);
        search.Page = page;

        // Price sorts use the same lowest price as the card
        query = search.Sort switch
        {
            VenueSort.PriceLow => query.OrderBy(v => v.Spaces
                .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active
                    && (type == null || s.Type == type) && s.Capacity >= people)
                .Min(s => s.HourlyPrice)).ThenBy(v => v.Name),
            VenueSort.PriceHigh => query.OrderByDescending(v => v.Spaces
                .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active
                    && (type == null || s.Type == type) && s.Capacity >= people)
                .Min(s => s.HourlyPrice)).ThenBy(v => v.Name),
            VenueSort.Name => query.OrderBy(v => v.Name),
            _ => query.OrderByDescending(v => v.PublishedAt)
        };

        var venues = await query
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(v => new
            {
                v.Id,
                v.Name,
                v.City,
                v.District,
                v.PhotoUrls,
                v.Amenities,
                MinHourlyPrice = v.Spaces
                    .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active
                        && (type == null || s.Type == type) && s.Capacity >= people)
                    .Min(s => s.HourlyPrice),
                SpaceTypes = v.Spaces
                    .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active)
                    .Select(s => s.Type)
                    .Distinct()
                    .ToList()
            })
            .ToListAsync();

        return new VenueIndexViewModel
        {
            Search = search,
            Cities = await GetCitiesAsync(),
            Districts = await GetDistrictsAsync(search.City),
            Venues = venues.Select(v => new VenueCardViewModel
            {
                Id = v.Id,
                Name = v.Name,
                City = v.City,
                District = v.District,
                CoverPhotoUrl = v.PhotoUrls.FirstOrDefault(),
                Amenities = v.Amenities,
                MinHourlyPrice = v.MinHourlyPrice,
                SpaceTypes = v.SpaceTypes.Order().ToList()
            }).ToList(),
            TotalCount = totalCount,
            Page = page,
            TotalPages = totalPages
        };
    }

    public async Task<VenuePageViewModel?> GetVenuePageAsync(Guid venueId, Guid? userId, bool isAdmin)
    {
        var venue = await db.Venues
            .AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == venueId);
        if (venue is null)
        {
            return null;
        }

        var isLive = venue.Status == VenueStatus.Active && venue.PublishedAt != null;
        if (!isLive && !isAdmin)
        {
            var isStaff = userId is not null && await db.VenueStaff.AnyAsync(s =>
                s.VenueId == venueId && s.UserId == userId && s.IsActive);
            if (!isStaff)
            {
                return null;
            }
        }

        var zones = await db.Zones
            .Where(z => z.VenueId == venueId)
            .OrderBy(z => z.SortOrder)
            .ThenBy(z => z.CreatedAt)
            .Select(z => new { z.Id, z.Name })
            .ToListAsync();

        var spaces = await db.Spaces
            .AsNoTracking()
            .Where(s => s.VenueId == venueId && !s.IsDeleted)
            .OrderBy(s => s.PositionIndex)
            .ThenBy(s => s.CreatedAt)
            .ToListAsync();

        var groups = zones
            .Select(z => new CatalogZoneViewModel
            {
                Name = z.Name,
                Spaces = spaces.Where(s => s.ZoneId == z.Id).Select(ToSpace).ToList()
            })
            .Where(g => g.Spaces.Count > 0)
            .ToList();

        var withoutZone = spaces.Where(s => s.ZoneId is null).Select(ToSpace).ToList();
        if (withoutZone.Count > 0)
        {
            groups.Add(new CatalogZoneViewModel { Spaces = withoutZone });
        }

        var workingHours = await settingsService.GetWorkingHoursAsync(venueId);

        return new VenuePageViewModel
        {
            Id = venue.Id,
            Name = venue.Name,
            Description = venue.Description,
            Address = venue.Address,
            City = venue.City,
            District = venue.District,
            Phone = venue.Phone,
            Email = venue.Email,
            PhotoUrls = venue.PhotoUrls,
            Amenities = venue.Amenities,
            Latitude = venue.Latitude,
            Longitude = venue.Longitude,
            FreeCancellationHours = venue.FreeCancellationHours,
            LateCancellationRefundPercent = venue.LateCancellationRefundPercent,
            WorkingDays = workingHours.Days,
            Zones = groups,
            Packages = await packageService.GetActiveAsync(venueId),
            IsPreview = !isLive
        };
    }

    private IQueryable<Venue> LiveVenues()
    {
        return db.Venues.Where(v => v.Status == VenueStatus.Active && v.PublishedAt != null);
    }

    private async Task<List<string>> GetDistrictsAsync(string? city)
    {
        if (string.IsNullOrWhiteSpace(city))
        {
            return new List<string>();
        }

        var districts = await LiveVenues()
            .Where(v => v.City == city)
            .Select(v => v.District)
            .Distinct()
            .ToListAsync();

        return districts.Order(TurkishOrder).ToList();
    }

    // Today in Türkiye
    private static DateOnly Today()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
    }

    private static CatalogSpaceViewModel ToSpace(Space space)
    {
        return new CatalogSpaceViewModel
        {
            Id = space.Id,
            Name = space.Name,
            Description = space.Description,
            Type = space.Type,
            Capacity = space.Capacity,
            HourlyPrice = space.HourlyPrice,
            Access = space.Access,
            MinBookingHours = space.MinBookingHours,
            MaxBookingHours = space.MaxBookingHours,
            IsUnderMaintenance = space.Status == SpaceStatus.Maintenance,
            PhotoUrls = space.PhotoUrls
        };
    }
}
