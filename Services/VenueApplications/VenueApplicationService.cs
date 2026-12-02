using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Amenities;
using CoWorkingHub.Services.Files;
using CoWorkingHub.Services.Locations;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.VenueApplications;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.VenueApplications;

public class VenueApplicationService(AppDbContext db, ILocationService locationService, IPhotoStorage photoStorage,
    IAmenityService amenityService)
    : IVenueApplicationService
{
    public const int MinPhotos = 3;
    public const int MaxPhotos = 15;

    public async Task<string?> GetApplyBlockedReasonAsync(Guid userId)
    {
        var isAdmin = await db.Users.AnyAsync(u => u.Id == userId && u.IsSystemAdmin);
        if (isAdmin)
        {
            return "The system administrator cannot apply for a venue.";
        }

        // A user cannot be a company employee and venue staff at the same time.
        var isCompanyMember = await db.CompanyMemberships.ActiveMembership().AnyAsync(m =>
            m.UserId == userId);
        if (isCompanyMember)
        {
            return "Company employees cannot apply for a venue. Please leave your company first.";
        }

        // One open application per user
        var hasOpenApplication = await db.VenueApplications.AnyAsync(a =>
            a.ApplicantId == userId &&
            (a.Status == ApplicationStatus.Draft ||
             a.Status == ApplicationStatus.Pending ||
             a.Status == ApplicationStatus.RevisionRequested));
        if (hasOpenApplication)
        {
            return "You already have an open application. Please finish it or wait for the review.";
        }

        return null;
    }

    public async Task<VenueApplicationIndexViewModel> GetMineAsync(Guid userId, ApplicationStatus? status)
    {
        var query = db.VenueApplications.Where(a => a.ApplicantId == userId);
        if (status is not null)
        {
            query = query.Where(a => a.Status == status);
        }

        var applications = await query
            .OrderByDescending(a => a.CreatedAt)
            .Select(a => new VenueApplicationListItemViewModel
            {
                Id = a.Id,
                Name = a.Name,
                City = a.City,
                District = a.District,
                Status = a.Status,
                ReviewNote = a.ReviewNote,
                CreatedAt = a.CreatedAt,
                SubmittedAt = a.SubmittedAt
            })
            .ToListAsync();

        return new VenueApplicationIndexViewModel
        {
            ApplyBlockedReason = await GetApplyBlockedReasonAsync(userId),
            Status = status,
            Applications = applications
        };
    }

    public async Task<VenueApplicationFormViewModel?> GetForEditAsync(Guid userId, Guid applicationId)
    {
        return await db.VenueApplications
            .Where(a => a.Id == applicationId && a.ApplicantId == userId)
            .Select(a => new VenueApplicationFormViewModel
            {
                Id = a.Id,
                Name = a.Name,
                Description = a.Description,
                Address = a.Address,
                City = a.City,
                District = a.District,
                Phone = a.Phone,
                Email = a.Email,
                AmenityIds = a.Amenities.Select(x => x.Id).ToList(),
                Latitude = a.Latitude,
                Longitude = a.Longitude,
                SharedDeskCount = a.SharedDeskCount,
                PrivateOfficeCount = a.PrivateOfficeCount,
                MeetingRoomCount = a.MeetingRoomCount,
                PhotoUrls = a.PhotoUrls,
                Status = a.Status,
                ReviewNote = a.ReviewNote
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult> CreateAsync(Guid userId, VenueApplicationFormViewModel model)
    {
        var blockedReason = await GetApplyBlockedReasonAsync(userId);
        if (blockedReason is not null)
        {
            return ServiceResult.Fail(blockedReason);
        }

        var application = new VenueApplication { ApplicantId = userId };
        db.VenueApplications.Add(application);

        return await SaveAsync(application, model);
    }

    public async Task<ServiceResult> UpdateAsync(Guid userId, Guid applicationId, VenueApplicationFormViewModel model)
    {
        var application = await db.VenueApplications
            .Include(a => a.Amenities)
            .FirstOrDefaultAsync(a => a.Id == applicationId && a.ApplicantId == userId);
        if (application is null)
        {
            return ServiceResult.Fail("Application not found.");
        }

        if (application.Status is not (ApplicationStatus.Draft or ApplicationStatus.RevisionRequested))
        {
            return ServiceResult.Fail("This application can no longer be edited.");
        }

        return await SaveAsync(application, model);
    }

    // Shared by create and update
    private async Task<ServiceResult> SaveAsync(VenueApplication application, VenueApplicationFormViewModel model)
    {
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

        if ((model.Latitude is null) != (model.Longitude is null))
        {
            return ServiceResult.Fail("Please pick the location on the map again.");
        }

        var removedPhotos = application.PhotoUrls.Intersect(model.RemovePhotoUrls).ToList();
        var keptPhotos = application.PhotoUrls.Except(removedPhotos).ToList();
        var photoCount = keptPhotos.Count + model.NewPhotos.Count;

        if (photoCount > MaxPhotos)
        {
            return ServiceResult.Fail($"You can add at most {MaxPhotos} photos.");
        }

        if (model.Submit && photoCount < MinPhotos)
        {
            return ServiceResult.Fail($"Please add at least {MinPhotos} photos before submitting.");
        }

        if (model.Submit && model.SharedDeskCount + model.PrivateOfficeCount + model.MeetingRoomCount == 0)
        {
            return ServiceResult.Fail("Please enter at least one shared desk, private office or meeting room before submitting.");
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
                // uploads/applications/{id}
                newPhotos.Add(await photoStorage.SaveAsync(photo, $"applications/{application.Id}"));
            }

            application.Name = model.Name.Trim();
            application.Description = model.Description.Trim();
            application.Address = model.Address.Trim();
            application.City = city;
            application.District = district;
            application.Phone = model.Phone.Trim();
            application.Email = model.Email.Trim();
            application.Amenities = amenities;
            application.Latitude = model.Latitude is null ? null : Math.Round(model.Latitude.Value, 6);
            application.Longitude = model.Longitude is null ? null : Math.Round(model.Longitude.Value, 6);
            application.SharedDeskCount = model.SharedDeskCount;
            application.PrivateOfficeCount = model.PrivateOfficeCount;
            application.MeetingRoomCount = model.MeetingRoomCount;
            application.PhotoUrls = keptPhotos.Concat(newPhotos).ToList();

            if (model.Submit)
            {
                application.Status = ApplicationStatus.Pending;
                application.SubmittedAt = DateTime.UtcNow;
            }

            await db.SaveChangesAsync();
        }
        catch
        {
            // Not saved, so the new files are removed
            foreach (var url in newPhotos)
            {
                photoStorage.Delete(url);
            }

            throw;
        }

        // Removed photos are deleted after the save
        foreach (var url in removedPhotos)
        {
            photoStorage.Delete(url);
        }

        return ServiceResult.Success();
    }
}
