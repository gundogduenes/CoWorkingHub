using System.Globalization;
using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Bookings;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.Catalog;
using CoWorkingHub.ViewModels.Home;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Catalog;

public class CatalogService(
    AppDbContext db,
    IVenueSettingsService settingsService,
    IPackageService packageService,
    ICorporateBookingService corporateService,
    ISpaceAvailabilityService availabilityService) : ICatalogService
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

    public async Task<List<PopularVenueViewModel>> GetPopularVenuesAsync(int count)
    {
        var today = TurkeyTime.Today.DayOfWeek;
        var venues = await LiveVenues()
            .Where(v => v.Spaces.Any(s => !s.IsDeleted && s.Status == SpaceStatus.Active))
            .OrderByDescending(v => db.Bookings.Count(b => b.VenueId == v.Id && b.Status != BookingStatus.Cancelled))
            .ThenBy(v => v.Name)
            .Take(count)
            .Select(v => new
            {
                v.Id,
                v.Name,
                v.City,
                v.District,
                v.Description,
                v.PhotoUrls,
                Amenities = v.Amenities.Where(a => a.IsActive).OrderBy(a => a.Name).Select(a => a.Name).ToList(),
                Today = v.WorkingHours.FirstOrDefault(w => w.DayOfWeek == today),
                DeskCount = v.Spaces.Count(s => !s.IsDeleted && s.Status == SpaceStatus.Active && s.Type == SpaceType.Desk),
                MeetingRoomCount = v.Spaces.Count(s => !s.IsDeleted && s.Status == SpaceStatus.Active && s.Type == SpaceType.MeetingRoom),
                PrivateOfficeCount = v.Spaces.Count(s => !s.IsDeleted && s.Status == SpaceStatus.Active && s.Type == SpaceType.PrivateOffice)
            })
            .ToListAsync();

        return venues.Select(v =>
        {
            string? todayHours = null;
            if (v.Today is not null && !v.Today.IsClosed)
            {
                todayHours = v.Today.OpenTime == TimeOnly.MinValue && v.Today.CloseTime == WorkingHourTime.Midnight
                    ? "Open 24 hours"
                    : $"{v.Today.OpenTime:HH:mm} - {WorkingHourTime.Text(v.Today.CloseTime)}";
            }

            return new PopularVenueViewModel
            {
                Id = v.Id,
                Name = v.Name,
                City = v.City,
                District = v.District,
                Description = v.Description,
                PhotoUrls = v.PhotoUrls,
                TodayHours = todayHours,
                DeskCount = v.DeskCount,
                MeetingRoomCount = v.MeetingRoomCount,
                PrivateOfficeCount = v.PrivateOfficeCount,
                Amenities = v.Amenities
            };
        }).ToList();
    }

    public async Task<VenueIndexViewModel> SearchAsync(VenueSearchViewModel search)
    {
        var query = LiveVenues();

        // The venue must have every chosen amenity
        var amenityNames = await db.Amenities.Where(a => a.IsActive).Select(a => a.Name).ToListAsync();
        search.Amenities = search.Amenities.Where(a => amenityNames.Contains(a)).Distinct().ToList();
        foreach (var name in search.Amenities)
        {
            query = query.Where(v => v.Amenities.Any(a => a.Name == name));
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
        var types = search.Types;
        var people = search.People is > 0 ? search.People.Value : 1;
        query = query.Where(v => v.Spaces.Any(s => !s.IsDeleted && s.Status == SpaceStatus.Active
            && (types.Count == 0 || types.Contains(s.Type)) && s.Capacity >= people));

        // With a date only venues that still have a matching space free that day are listed
        if (search.Date is not null)
        {
            var venueIds = await query.Select(v => v.Id).ToListAsync();
            var available = await availabilityService.GetAvailableSpaceIdsAsync(venueIds, search.Date.Value, null, null);
            var freeVenueIds = await db.Spaces
                .Where(s => available.Contains(s.Id) && (types.Count == 0 || types.Contains(s.Type)) && s.Capacity >= people)
                .Select(s => s.VenueId)
                .Distinct()
                .ToListAsync();
            query = query.Where(v => freeVenueIds.Contains(v.Id));
        }

        // Only "map" and "grid" are kept; the map view loads every venue (pages only on large screens)
        search.View = search.View is "map" or "grid" ? search.View : null;
        var isMapView = search.View == "map";

        var totalCount = await query.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)PageSize));
        var page = Math.Clamp(search.Page, 1, totalPages);
        search.Page = page;

        // Price sorts use the same lowest price as the card
        // Private offices have no hourly price; with only offices filtered the venue's lowest hourly price is used
        query = search.Sort switch
        {
            VenueSort.PriceLow => query.OrderBy(v => v.Spaces
                .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active && s.Type != SpaceType.PrivateOffice
                    && (types.Count == 0 || types.Contains(s.Type)) && s.Capacity >= people)
                .Min(s => (decimal?)s.HourlyPrice) ?? v.Spaces
                .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active && s.Type != SpaceType.PrivateOffice)
                .Min(s => (decimal?)s.HourlyPrice)).ThenBy(v => v.Name),
            VenueSort.PriceHigh => query.OrderByDescending(v => v.Spaces
                .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active && s.Type != SpaceType.PrivateOffice
                    && (types.Count == 0 || types.Contains(s.Type)) && s.Capacity >= people)
                .Min(s => (decimal?)s.HourlyPrice) ?? v.Spaces
                .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active && s.Type != SpaceType.PrivateOffice)
                .Min(s => (decimal?)s.HourlyPrice)).ThenBy(v => v.Name),
            VenueSort.Name => query.OrderBy(v => v.Name),
            _ => query.OrderByDescending(v => v.PublishedAt)
        };

        var pageQuery = isMapView ? query : query.Skip((page - 1) * PageSize).Take(PageSize);
        var venues = await pageQuery
            .Select(v => new
            {
                v.Id,
                v.Name,
                v.City,
                v.District,
                v.PhotoUrls,
                v.Latitude,
                v.Longitude,
                Amenities = v.Amenities.Where(a => a.IsActive).OrderBy(a => a.Name).Select(a => a.Name).ToList(),
                MinHourlyPrice = v.Spaces
                    .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active && s.Type != SpaceType.PrivateOffice
                        && (types.Count == 0 || types.Contains(s.Type)) && s.Capacity >= people)
                    .Min(s => (decimal?)s.HourlyPrice) ?? v.Spaces
                    .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active && s.Type != SpaceType.PrivateOffice)
                    .Min(s => (decimal?)s.HourlyPrice) ?? 0,
                SpaceTypes = v.Spaces
                    .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active)
                    .Select(s => s.Type)
                    .Distinct()
                    .ToList()
            })
            .ToListAsync();

        // The map shows every venue that matches the filters, not only this page
        var mapVenues = await query
            .Where(v => v.Latitude != null && v.Longitude != null)
            .Select(v => new
            {
                v.Id,
                v.Latitude,
                v.Longitude,
                MinHourlyPrice = v.Spaces
                    .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active && s.Type != SpaceType.PrivateOffice
                        && (types.Count == 0 || types.Contains(s.Type)) && s.Capacity >= people)
                    .Min(s => (decimal?)s.HourlyPrice) ?? v.Spaces
                    .Where(s => !s.IsDeleted && s.Status == SpaceStatus.Active && s.Type != SpaceType.PrivateOffice)
                    .Min(s => (decimal?)s.HourlyPrice) ?? 0
            })
            .ToListAsync();

        var locations = await LiveVenues()
            .Select(v => new { v.City, v.District })
            .Distinct()
            .ToListAsync();
        var districtsByCity = locations
            .GroupBy(location => location.City)
            .ToDictionary(
                group => group.Key,
                group => group.Select(location => location.District).Order(TurkishOrder).ToList());
        var cities = districtsByCity.Keys.Order(TurkishOrder).ToList();
        var districts = search.City is not null && districtsByCity.TryGetValue(search.City, out var cityDistricts)
            ? cityDistricts
            : new List<string>();

        return new VenueIndexViewModel
        {
            Search = search,
            Cities = cities,
            Districts = districts,
            DistrictsByCity = districtsByCity,
            Venues = venues.Select(v => new VenueCardViewModel
            {
                Id = v.Id,
                Name = v.Name,
                City = v.City,
                District = v.District,
                CoverPhotoUrl = v.PhotoUrls.FirstOrDefault(),
                PhotoUrls = v.PhotoUrls,
                Amenities = v.Amenities,
                Latitude = v.Latitude,
                Longitude = v.Longitude,
                MinHourlyPrice = v.MinHourlyPrice,
                SpaceTypes = v.SpaceTypes.Order().ToList(),
                Date = search.Date
            }).ToList(),
            MapPins = mapVenues.Select(v => new VenueMapPinViewModel
            {
                Id = v.Id,
                Latitude = v.Latitude!.Value,
                Longitude = v.Longitude!.Value,
                MinHourlyPrice = v.MinHourlyPrice
            }).ToList(),
            TotalCount = totalCount,
            Page = page,
            TotalPages = totalPages,
            PageSize = PageSize
        };
    }

    public async Task<VenuePageViewModel?> GetVenuePageAsync(Guid venueId, Guid? userId, bool isAdmin, DateOnly? date)
    {
        var venue = await db.Venues
            .AsNoTracking()
            .Include(v => v.Amenities.Where(a => a.IsActive).OrderBy(a => a.Name))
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

        Guid? companyId = null;
        if (userId is not null)
        {
            companyId = await db.CompanyMemberships.ActiveMembership()
                .Where(m => m.UserId == userId)
                .Select(m => (Guid?)m.CompanyId)
                .FirstOrDefaultAsync();
        }

        // Days with no free space can't be chosen; without a date the page opens on the first free day
        var today = Today();
        var maxDate = today.AddDays(BookingService.MaxDaysAhead);
        var fullDays = await availabilityService.GetFullDaysAsync(venueId, today, maxDate, companyId, userId);
        var day = date is not null && date >= today && date <= maxDate ? date.Value : today;
        if (date is null)
        {
            while (fullDays.Contains(day) && day < maxDate)
            {
                day = day.AddDays(1);
            }
        }

        var available = await availabilityService.GetAvailableSpaceIdsAsync(new List<Guid> { venueId }, day, companyId, userId);

        var groups = zones
            .Select(z => ToZone(z.Id, z.Name, spaces.Where(s => s.ZoneId == z.Id).ToList(), available))
            .Where(g => g.Spaces.Count > 0 || g.DeskPools.Count > 0)
            .ToList();

        var withoutZone = spaces.Where(s => s.ZoneId is null).ToList();
        if (withoutZone.Count > 0)
        {
            groups.Add(ToZone(null, null, withoutZone, available));
        }

        var workingHours = await settingsService.GetWorkingHoursAsync(venueId);
        var closedDays = await db.WorkingHours
            .Where(w => w.VenueId == venueId && w.IsClosed)
            .Select(w => w.DayOfWeek)
            .ToListAsync();

        // Members of a company subscribed here; never the admin or the venue's own staff
        var canBookCorporateOnly = false;
        if (userId is not null && !isAdmin)
        {
            var isOwnStaff = await db.VenueStaff.AnyAsync(s => s.VenueId == venueId && s.UserId == userId && s.IsActive);
            canBookCorporateOnly = !isOwnStaff && await corporateService.CanBookCorporateOnlyAsync(userId.Value, venueId, Today());
        }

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
            Amenities = venue.Amenities.Select(a => new AmenityViewModel
            {
                Id = a.Id,
                Name = a.Name,
                Icon = a.Icon
            }).ToList(),
            WifiSpeedMbps = venue.WifiSpeedMbps,
            Latitude = venue.Latitude,
            Longitude = venue.Longitude,
            FreeCancellationHours = venue.FreeCancellationHours,
            LateCancellationRefundPercent = venue.LateCancellationRefundPercent,
            WorkingDays = workingHours.Days,
            Zones = groups,
            Packages = await packageService.GetActiveAsync(venueId),
            IsPreview = !isLive,
            CanBookCorporateOnly = canBookCorporateOnly,
            CanRentOffice = companyId is not null && !isAdmin,
            Date = day,
            MinDate = today,
            MaxDate = maxDate,
            ClosedDays = closedDays,
            FullDays = fullDays.OrderBy(d => d).ToList()
        };
    }

    private IQueryable<Venue> LiveVenues()
    {
        return db.Venues.Where(v => v.Status == VenueStatus.Active && v.PublishedAt != null);
    }

    // Today in Türkiye
    private static DateOnly Today()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
    }

    // Desks with the same settings form one pool, the same way BookingService picks them
    private static CatalogZoneViewModel ToZone(Guid? id, string? name, List<Space> spaces, HashSet<Guid> available)
    {
        var zone = new CatalogZoneViewModel
        {
            Id = id,
            Name = name,
            Spaces = spaces.Where(s => s.Type != SpaceType.Desk).Select(s => ToSpace(s, available)).ToList()
        };

        var pools = spaces
            .Where(s => s.Type == SpaceType.Desk)
            .GroupBy(s => new { s.HourlyPrice, s.Capacity, s.Access, s.MinBookingHours, s.MaxBookingHours });
        foreach (var pool in pools)
        {
            var desks = pool.ToList();
            var activeDesks = desks.Where(d => d.Status == SpaceStatus.Active).ToList();
            var shownDesks = activeDesks.Count > 0 ? activeDesks : desks;
            var first = shownDesks.First();
            zone.DeskPools.Add(new CatalogDeskPoolViewModel
            {
                SpaceId = first.Id,
                FirstDeskName = first.Name,
                LastDeskName = shownDesks.Last().Name,
                DeskCount = shownDesks.Count,
                Description = first.Description,
                Capacity = first.Capacity,
                HourlyPrice = first.HourlyPrice,
                Access = first.Access,
                MinBookingHours = first.MinBookingHours,
                MaxBookingHours = first.MaxBookingHours,
                IsUnderMaintenance = activeDesks.Count == 0,
                IsAvailable = activeDesks.Any(d => available.Contains(d.Id)),
                PhotoUrls = desks.FirstOrDefault(d => d.PhotoUrls.Count > 0)?.PhotoUrls ?? new List<string>()
            });
        }

        return zone;
    }

    private static CatalogSpaceViewModel ToSpace(Space space, HashSet<Guid> available)
    {
        return new CatalogSpaceViewModel
        {
            Id = space.Id,
            Name = space.Name,
            Description = space.Description,
            Type = space.Type,
            Capacity = space.Capacity,
            HourlyPrice = space.HourlyPrice,
            MonthlyPrice = space.MonthlyPrice,
            Access = space.Access,
            MinBookingHours = space.MinBookingHours,
            MaxBookingHours = space.MaxBookingHours,
            IsUnderMaintenance = space.Status == SpaceStatus.Maintenance,
            IsAvailable = available.Contains(space.Id),
            PhotoUrls = space.PhotoUrls
        };
    }
}
