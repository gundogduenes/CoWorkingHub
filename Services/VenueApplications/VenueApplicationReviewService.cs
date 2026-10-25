using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Files;
using CoWorkingHub.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.VenueApplications;

public class VenueApplicationReviewService(AppDbContext db, IPhotoStorage photoStorage) : IVenueApplicationReviewService
{
    public async Task<int> CountPendingAsync()
    {
        return await db.VenueApplications.CountAsync(a => a.Status == ApplicationStatus.Pending);
    }

    public async Task<ApplicationIndexViewModel> GetListAsync(ApplicationStatus? status)
    {
        var query = db.VenueApplications.Where(a => a.Status != ApplicationStatus.Draft);
        if (status is not null)
        {
            query = query.Where(a => a.Status == status);
        }

        var items = await query
            .OrderBy(a => a.Status != ApplicationStatus.Pending)
            .ThenByDescending(a => a.SubmittedAt)
            .Select(a => new ApplicationListItemViewModel
            {
                Id = a.Id,
                Name = a.Name,
                City = a.City,
                District = a.District,
                ApplicantName = a.Applicant.FirstName + " " + a.Applicant.LastName,
                ApplicantEmail = a.Applicant.Email,
                Status = a.Status,
                SubmittedAt = a.SubmittedAt
            })
            .ToListAsync();

        return new ApplicationIndexViewModel
        {
            Status = status,
            PendingCount = await CountPendingAsync(),
            Items = items
        };
    }

    public async Task<ApplicationDetailsViewModel?> GetDetailsAsync(Guid applicationId)
    {
        return await db.VenueApplications
            .Where(a => a.Id == applicationId && a.Status != ApplicationStatus.Draft)
            .Select(a => new ApplicationDetailsViewModel
            {
                Id = a.Id,
                Name = a.Name,
                Description = a.Description,
                Address = a.Address,
                City = a.City,
                District = a.District,
                Phone = a.Phone,
                Email = a.Email,
                PhotoUrls = a.PhotoUrls,
                Amenities = a.Amenities,
                SharedDeskCount = a.SharedDeskCount,
                PrivateOfficeCount = a.PrivateOfficeCount,
                MeetingRoomCount = a.MeetingRoomCount,
                ApplicantName = a.Applicant.FirstName + " " + a.Applicant.LastName,
                ApplicantEmail = a.Applicant.Email,
                ApplicantPhone = a.Applicant.Phone,
                Status = a.Status,
                SubmittedAt = a.SubmittedAt,
                ReviewedAt = a.ReviewedAt,
                ReviewedByName = a.ReviewedBy == null ? null : a.ReviewedBy.FirstName + " " + a.ReviewedBy.LastName,

                // The old note stays after a resubmit, so a pending application with a note was sent back before.
                ReviewNote = a.Status == ApplicationStatus.RevisionRequested || a.Status == ApplicationStatus.Rejected
                    ? a.ReviewNote
                    : null,
                PreviousReviewNote = a.Status == ApplicationStatus.Pending ? a.ReviewNote : null,
                PreviousReviewedAt = a.Status == ApplicationStatus.Pending && a.ReviewNote != null ? a.ReviewedAt : null,
                VenueId = a.VenueId
            })
            .FirstOrDefaultAsync();
    }

    public async Task<ServiceResult> ApproveAsync(Guid applicationId, Guid adminId)
    {
        var application = await db.VenueApplications
            .Include(a => a.Applicant)
            .FirstOrDefaultAsync(a => a.Id == applicationId);
        if (application is null || application.Status != ApplicationStatus.Pending)
        {
            return ServiceResult.Fail("Only applications waiting for review can be approved.");
        }

        if (application.Applicant.DeletedAt is not null)
        {
            return ServiceResult.Fail("The applicant's account has been deleted.");
        }

        // The applicant may have joined a company after applying.
        var isCompanyMember = await db.CompanyMemberships.AnyAsync(m =>
            m.UserId == application.ApplicantId && m.EndedAt == null && m.Company.ClosedAt == null);
        if (isCompanyMember)
        {
            return ServiceResult.Fail("The applicant is now a company employee and cannot manage a venue.");
        }

        // The venue gets its own copies of the photos
        var venueId = Guid.CreateVersion7();
        var venuePhotos = new List<string>();
        try
        {
            foreach (var url in application.PhotoUrls)
            {
                venuePhotos.Add(photoStorage.Copy(url, $"venues/{venueId}"));
            }

            var venue = new Venue
            {
                Id = venueId,
                Name = application.Name,
                Description = application.Description,
                Address = application.Address,
                City = application.City,
                District = application.District,
                Phone = application.Phone,
                Email = application.Email,
                PhotoUrls = venuePhotos,
                Amenities = application.Amenities.ToList(),
                // Not on the site until the manager activates it
                Status = VenueStatus.Inactive
            };
            db.Venues.Add(venue);

            db.VenueStaff.Add(new VenueStaff
            {
                VenueId = venue.Id,
                UserId = application.ApplicantId,
                Role = VenueStaffRole.Manager
            });

            application.VenueId = venue.Id;
            application.Status = ApplicationStatus.Approved;
            application.ReviewedAt = DateTime.UtcNow;
            application.ReviewedById = adminId;

            // Saved together in one SaveChanges
            await db.SaveChangesAsync();
        }
        catch
        {
            foreach (var url in venuePhotos)
            {
                photoStorage.Delete(url);
            }

            throw;
        }

        return ServiceResult.Success();
    }

    public Task<ServiceResult> RequestRevisionAsync(Guid applicationId, Guid adminId, string note) =>
        CloseReviewAsync(applicationId, adminId, note, ApplicationStatus.RevisionRequested);

    public Task<ServiceResult> RejectAsync(Guid applicationId, Guid adminId, string note) =>
        CloseReviewAsync(applicationId, adminId, note, ApplicationStatus.Rejected);

    // Revision: can be edited again. Rejected: final.
    private async Task<ServiceResult> CloseReviewAsync(Guid applicationId, Guid adminId, string note, ApplicationStatus newStatus)
    {
        var application = await db.VenueApplications.FirstOrDefaultAsync(a => a.Id == applicationId);
        if (application is null || application.Status != ApplicationStatus.Pending)
        {
            return ServiceResult.Fail("Only applications waiting for review can be answered.");
        }

        if (string.IsNullOrWhiteSpace(note))
        {
            return ServiceResult.Fail("Please write a note for the applicant.");
        }

        application.Status = newStatus;
        application.ReviewNote = note.Trim();
        application.ReviewedAt = DateTime.UtcNow;
        application.ReviewedById = adminId;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }
}
