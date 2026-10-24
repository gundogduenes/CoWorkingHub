using CoWorkingHub.Data;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Venues;

public class VenueAccessService(AppDbContext db) : IVenueAccessService
{
    public async Task<CurrentVenueViewModel?> GetCurrentAsync(Guid userId, Guid? preferredVenueId)
    {
        var roles = await db.VenueStaff
            .Where(s => s.UserId == userId && s.IsActive)
            .OrderBy(s => s.Venue.Name)
            .Select(s => new
            {
                s.VenueId,
                s.Venue.Name,
                s.Venue.Status,
                IsPublished = s.Venue.PublishedAt != null,
                s.Role
            })
            .ToListAsync();

        if (roles.Count == 0)
        {
            return null;
        }

        var current = roles.FirstOrDefault(r => r.VenueId == preferredVenueId) ?? roles[0];

        return new CurrentVenueViewModel
        {
            Id = current.VenueId,
            Name = current.Name,
            Status = current.Status,
            Role = current.Role,
            IsPublished = current.IsPublished,
            Venues = roles.Select(r => new VenueOptionViewModel { Id = r.VenueId, Name = r.Name }).ToList()
        };
    }

    public async Task<bool> IsManagerAsync(Guid userId, Guid venueId)
    {
        return await db.VenueStaff.AnyAsync(s =>
            s.UserId == userId && s.VenueId == venueId && s.IsActive && s.Role == VenueStaffRole.Manager);
    }
}
