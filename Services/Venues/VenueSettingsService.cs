using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Amenities;
using CoWorkingHub.Services.Files;
using CoWorkingHub.Services.Locations;
using CoWorkingHub.Services.VenueApplications;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Venues;

public class VenueSettingsService(
    AppDbContext db,
    IVenueAccessService accessService,
    ILocationService locationService,
    IPhotoStorage photoStorage,
    IAmenityService amenityService) : IVenueSettingsService
{
    private const string NotManager = "Only the venue manager can change this.";

    // Monday first, the way the week is shown
    private static readonly DayOfWeek[] Week =
    [
        DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday,
        DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday
    ];

    public async Task<VenueDashboardViewModel?> GetDashboardAsync(Guid venueId)
    {
        var venue = await db.Venues
            .Where(v => v.Id == venueId)
            .Select(v => new
            {
                v.Name,
                v.Address,
                v.City,
                v.District,
                v.PhotoUrls,
                v.Status,
                v.SuspensionReason,
                IsPublished = v.PublishedAt != null,
                HasWorkingHours = v.WorkingHours.Any(),
                HasOpenDay = v.WorkingHours.Any(w => !w.IsClosed),
                ZoneCount = v.Zones.Count,
                SpaceCount = v.Spaces.Count(s => !s.IsDeleted),
                ActivePricedSpaceCount = v.Spaces.Count(s => !s.IsDeleted && s.Status == SpaceStatus.Active && (s.HourlyPrice > 0 || s.MonthlyPrice > 0)),
                StaffCount = v.Staff.Count(s => s.IsActive),
                v.FreeCancellationHours,
                v.LateCancellationRefundPercent
            })
            .FirstOrDefaultAsync();

        if (venue is null)
        {
            return null;
        }

        return new VenueDashboardViewModel
        {
            Name = venue.Name,
            Address = venue.Address,
            City = venue.City,
            District = venue.District,
            CoverPhotoUrl = venue.PhotoUrls.FirstOrDefault(),
            PhotoCount = venue.PhotoUrls.Count,
            Status = venue.Status,
            SuspensionReason = venue.SuspensionReason,
            IsPublished = venue.IsPublished,
            HasWorkingHours = venue.HasWorkingHours,
            HasPhoto = venue.PhotoUrls.Count > 0,
            HasOpenDay = venue.HasOpenDay,
            ZoneCount = venue.ZoneCount,
            SpaceCount = venue.SpaceCount,
            ActivePricedSpaceCount = venue.ActivePricedSpaceCount,
            CanGoLive = venue.Status != VenueStatus.Suspended && venue.PhotoUrls.Count > 0 && venue.HasOpenDay
                && venue.ZoneCount > 0 && venue.ActivePricedSpaceCount > 0,
            StaffCount = venue.StaffCount,
            FreeCancellationHours = venue.FreeCancellationHours,
            LateCancellationRefundPercent = venue.LateCancellationRefundPercent
        };
    }

    public async Task<VenueDetailsViewModel?> GetDetailsAsync(Guid venueId)
    {
        return await db.Venues
            .Where(v => v.Id == venueId)
            .Select(v => new VenueDetailsViewModel
            {
                Name = v.Name,
                Description = v.Description,
                Address = v.Address,
                City = v.City,
                District = v.District,
                Phone = v.Phone,
                Email = v.Email,
                AmenityIds = v.Amenities.Select(a => a.Id).ToList(),
                WifiName = v.WifiName,
                WifiSpeedMbps = v.WifiSpeedMbps,
                WifiPassword = v.WifiPassword,
                Latitude = v.Latitude,
                Longitude = v.Longitude,
                PhotoUrls = v.PhotoUrls
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult> UpdateDetailsAsync(Guid userId, Guid venueId, VenueDetailsViewModel model)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var venue = await db.Venues
            .Include(v => v.Amenities)
            .FirstOrDefaultAsync(v => v.Id == venueId);
        if (venue is null)
        {
            return ServiceResult.Fail("Venue not found.");
        }

        var city = model.City.Trim();
        var district = model.District.Trim();
        if (!locationService.IsValid(city, district))
        {
            return ServiceResult.Fail("Please choose a valid city and district.");
        }

        var amenities = await amenityService.GetChosenAsync(model.AmenityIds);
        if (amenities is null)
        {
            return ServiceResult.Fail("Please choose amenities from the list.");
        }

        if (model.WifiSpeedMbps is not null && !VenueWifiSpeeds.All.Contains(model.WifiSpeedMbps.Value))
        {
            return ServiceResult.Fail("Please choose a Wi-Fi speed from the list.");
        }

        var wifiName = string.IsNullOrWhiteSpace(model.WifiName) ? null : model.WifiName.Trim();
        var wifiPassword = string.IsNullOrWhiteSpace(model.WifiPassword) ? null : model.WifiPassword.Trim();
        if (wifiPassword is not null && wifiName is null)
        {
            return ServiceResult.Fail("Please enter the Wi-Fi network name.");
        }

        if ((model.Latitude is null) != (model.Longitude is null))
        {
            return ServiceResult.Fail("Please pick the location on the map again.");
        }

        var removedPhotos = venue.PhotoUrls.Intersect(model.RemovePhotoUrls).ToList();
        var keptPhotos = venue.PhotoUrls.Except(removedPhotos).ToList();

        // New order from drag and drop; the first photo is the cover, unknown URLs are ignored
        if (model.PhotoOrder.Count > 0)
        {
            keptPhotos = model.PhotoOrder.Where(keptPhotos.Contains)
                .Concat(keptPhotos.Except(model.PhotoOrder))
                .Distinct()
                .ToList();
        }

        var photoCount = keptPhotos.Count + model.NewPhotos.Count;

        // Same limit as the application form
        if (photoCount > VenueApplicationService.MaxPhotos)
        {
            return ServiceResult.Fail($"You can add at most {VenueApplicationService.MaxPhotos} photos.");
        }

        if (photoCount == 0)
        {
            return ServiceResult.Fail("A venue needs at least one photo.");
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
                newPhotos.Add(await photoStorage.SaveAsync(photo, $"venues/{venue.Id}"));
            }

            venue.Name = model.Name.Trim();
            venue.Description = model.Description.Trim();
            venue.Address = model.Address.Trim();
            venue.City = city;
            venue.District = district;
            venue.Phone = model.Phone.Trim();
            venue.Email = model.Email.Trim();
            venue.Amenities = amenities;
            venue.WifiName = wifiName;
            venue.WifiSpeedMbps = model.WifiSpeedMbps;
            venue.WifiPassword = wifiPassword;
            venue.Latitude = model.Latitude is null ? null : Math.Round(model.Latitude.Value, 6);
            venue.Longitude = model.Longitude is null ? null : Math.Round(model.Longitude.Value, 6);
            venue.PhotoUrls = keptPhotos.Concat(newPhotos).ToList();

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

    public async Task<WorkingHoursViewModel> GetWorkingHoursAsync(Guid venueId)
    {
        var saved = await db.WorkingHours
            .Where(w => w.VenueId == venueId)
            .ToListAsync();

        // Days that were never saved are shown as closed
        var days = Week.Select(day =>
        {
            var hour = saved.FirstOrDefault(w => w.DayOfWeek == day);
            return hour is null
                ? new WorkingDayViewModel { Day = day, IsClosed = true }
                : new WorkingDayViewModel
                {
                    Day = day,
                    IsClosed = hour.IsClosed,
                    IsOpen24Hours = !hour.IsClosed && hour.OpenTime == TimeOnly.MinValue && WorkingHourTime.ToHour(hour.CloseTime) == 24,
                    OpenHour = hour.OpenTime.Hour,
                    CloseHour = WorkingHourTime.ToHour(hour.CloseTime)
                };
        });

        return new WorkingHoursViewModel { Days = days.ToList() };
    }

    public async Task<ServiceResult> UpdateWorkingHoursAsync(Guid userId, Guid venueId, WorkingHoursViewModel model)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        if (model.Days.Count != 7 || model.Days.Select(d => d.Day).Distinct().Count() != 7)
        {
            return ServiceResult.Fail("Please fill in all seven days.");
        }

        var bothChosen = model.Days.FirstOrDefault(d => d.IsClosed && d.IsOpen24Hours);
        if (bothChosen is not null)
        {
            return ServiceResult.Fail($"{bothChosen.Day}: choose either closed or open 24 hours.");
        }

        var wrongDay = model.Days.FirstOrDefault(d => !d.IsClosed && !d.IsOpen24Hours && d.CloseHour <= d.OpenHour);
        if (wrongDay is not null)
        {
            return ServiceResult.Fail($"{wrongDay.Day}: the closing time must be after the opening time.");
        }

        if (model.Days.All(d => d.IsClosed))
        {
            return ServiceResult.Fail("The venue must be open on at least one day.");
        }

        var saved = await db.WorkingHours
            .Where(w => w.VenueId == venueId)
            .ToListAsync();

        foreach (var day in model.Days)
        {
            var hour = saved.FirstOrDefault(w => w.DayOfWeek == day.Day);
            if (hour is null)
            {
                hour = new WorkingHour { VenueId = venueId, DayOfWeek = day.Day };
                db.WorkingHours.Add(hour);
            }

            hour.IsClosed = day.IsClosed;
            if (day.IsClosed)
            {
                hour.OpenTime = TimeOnly.MinValue;
                hour.CloseTime = TimeOnly.MinValue;
            }
            else if (day.IsOpen24Hours)
            {
                hour.OpenTime = TimeOnly.MinValue;
                hour.CloseTime = WorkingHourTime.ToTime(24);
            }
            else
            {
                hour.OpenTime = new TimeOnly(day.OpenHour, 0);
                hour.CloseTime = WorkingHourTime.ToTime(day.CloseHour);
            }
        }

        await db.SaveChangesAsync();
        return ServiceResult.Success();
    }

    public async Task<CancellationPolicyViewModel?> GetCancellationPolicyAsync(Guid venueId)
    {
        return await db.Venues
            .Where(v => v.Id == venueId)
            .Select(v => new CancellationPolicyViewModel
            {
                FreeCancellationHours = v.FreeCancellationHours,
                LateCancellationRefundPercent = v.LateCancellationRefundPercent
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult> UpdateCancellationPolicyAsync(Guid userId, Guid venueId, CancellationPolicyViewModel model)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var venue = await db.Venues.FirstOrDefaultAsync(v => v.Id == venueId);
        if (venue is null)
        {
            return ServiceResult.Fail("Venue not found.");
        }

        venue.FreeCancellationHours = model.FreeCancellationHours;
        venue.LateCancellationRefundPercent = model.LateCancellationRefundPercent;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> GoLiveAsync(Guid userId, Guid venueId)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var dashboard = await GetDashboardAsync(venueId);
        if (dashboard is null)
        {
            return ServiceResult.Fail("Venue not found.");
        }

        if (dashboard.Status == VenueStatus.Suspended)
        {
            return ServiceResult.Fail("This venue is suspended by the admin.");
        }

        if (dashboard.Status == VenueStatus.Active)
        {
            return ServiceResult.Success();
        }

        if (!dashboard.CanGoLive)
        {
            return ServiceResult.Fail("Please complete all setup steps first.");
        }

        var venue = await db.Venues.FirstAsync(v => v.Id == venueId);
        venue.Status = VenueStatus.Active;
        venue.PublishedAt ??= DateTime.UtcNow;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> TakeOfflineAsync(Guid userId, Guid venueId)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail(NotManager);
        }

        var venue = await db.Venues.FirstOrDefaultAsync(v => v.Id == venueId);
        if (venue is null)
        {
            return ServiceResult.Fail("Venue not found.");
        }

        if (venue.Status != VenueStatus.Active)
        {
            return ServiceResult.Fail("Only a live venue can be taken offline.");
        }

        venue.Status = VenueStatus.Inactive;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<bool> TakeOfflineIfIncompleteAsync(Guid venueId)
    {
        var dashboard = await GetDashboardAsync(venueId);
        if (dashboard is null || dashboard.Status != VenueStatus.Active || dashboard.CanGoLive)
        {
            return false;
        }

        var venue = await db.Venues.FirstAsync(v => v.Id == venueId);
        venue.Status = VenueStatus.Inactive;
        await db.SaveChangesAsync();

        return true;
    }
}
