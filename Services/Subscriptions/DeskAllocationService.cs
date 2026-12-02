using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Notifications;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.CompanyPanel;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Subscriptions;

public class DeskAllocationService(
    AppDbContext db,
    IVenueAccessService accessService,
    INotificationService notificationService) : IDeskAllocationService
{
    public async Task<List<DeskZoneOptionViewModel>> GetZoneOptionsAsync(Guid venueId, DateOnly startDate, DateOnly endDate, int deskCount)
    {
        var desks = await GetFreeSpacesAsync(venueId, SpaceType.Desk, startDate, endDate, null);

        return desks
            .Where(s => s.Zone is not null)
            .GroupBy(s => s.Zone!)
            .Where(g => g.Count() >= deskCount)
            .OrderBy(g => g.Key.SortOrder)
            .ThenBy(g => g.Key.CreatedAt)
            .Select(g => new DeskZoneOptionViewModel { Id = g.Key.Id, Name = g.Key.Name, FreeDeskCount = g.Count() })
            .ToList();
    }

    public async Task<List<Space>> PickDesksAsync(Guid venueId, Guid zoneId, DateOnly startDate, DateOnly endDate, int deskCount)
    {
        var desks = (await GetFreeSpacesAsync(venueId, SpaceType.Desk, startDate, endDate, null))
            .Where(s => s.ZoneId == zoneId)
            .Take(deskCount)
            .ToList();

        return desks.Count == deskCount ? desks : new List<Space>();
    }

    public async Task<List<Space>> PickKeepingDesksAsync(Guid venueId, Guid subscriptionId, DateOnly startDate, DateOnly endDate, int deskCount)
    {
        var current = await db.DeskAllocations
            .Include(a => a.Space)
            .Where(a => a.SubscriptionId == subscriptionId && a.Space.Type == SpaceType.Desk)
            .OrderByDescending(a => a.EndDate)
            .ThenBy(a => a.Space.PositionIndex)
            .ToListAsync();
        if (current.Count == 0)
        {
            return new List<Space>();
        }

        var zoneId = current[0].Space.ZoneId;
        var currentIds = current.Select(a => a.SpaceId).ToList();
        var free = (await GetFreeSpacesAsync(venueId, SpaceType.Desk, startDate, endDate, null, subscriptionId))
            .Where(s => s.ZoneId == zoneId)
            .ToList();

        // Current desks first, then the next free ones of the zone
        var desks = free.Where(s => currentIds.Contains(s.Id))
            .Concat(free.Where(s => !currentIds.Contains(s.Id)))
            .Take(deskCount)
            .ToList();

        return desks.Count == deskCount ? desks : new List<Space>();
    }

    public async Task<List<SpaceOptionViewModel>> GetFreeOfficesAsync(Guid venueId, Guid? keepSubscriptionId, DateOnly startDate, DateOnly endDate)
    {
        var offices = await GetFreeSpacesAsync(venueId, SpaceType.PrivateOffice, startDate, endDate, null, keepSubscriptionId);

        return offices
            .Select(s => new SpaceOptionViewModel { Id = s.Id, Name = s.Name, ZoneName = s.Zone?.Name })
            .ToList();
    }

    public async Task<List<Space>> PickChosenOfficesAsync(Guid venueId, Guid? keepSubscriptionId, DateOnly startDate, DateOnly endDate,
        List<Guid> officeIds, int officeCount)
    {
        var chosenIds = officeIds.Distinct().ToList();
        if (chosenIds.Count != officeCount)
        {
            return new List<Space>();
        }

        var offices = (await GetFreeSpacesAsync(venueId, SpaceType.PrivateOffice, startDate, endDate, null, keepSubscriptionId))
            .Where(s => chosenIds.Contains(s.Id))
            .ToList();

        return offices.Count == officeCount ? offices : new List<Space>();
    }

    public Task<List<Guid>> GetCurrentOfficeIdsAsync(Guid subscriptionId)
    {
        return db.DeskAllocations
            .Where(a => a.SubscriptionId == subscriptionId && a.Space.Type == SpaceType.PrivateOffice)
            .OrderByDescending(a => a.EndDate)
            .Select(a => a.SpaceId)
            .Distinct()
            .ToListAsync();
    }

    public async Task<List<Space>> PickOfficesAsync(Guid venueId, Guid? keepSubscriptionId, DateOnly startDate, DateOnly endDate, int officeCount)
    {
        var currentIds = new List<Guid>();
        if (keepSubscriptionId is not null)
        {
            currentIds = await GetCurrentOfficeIdsAsync(keepSubscriptionId.Value);
        }

        var free = await GetFreeSpacesAsync(venueId, SpaceType.PrivateOffice, startDate, endDate, null, keepSubscriptionId);

        // Current offices first, then the next free ones
        var offices = free.Where(s => currentIds.Contains(s.Id))
            .Concat(free.Where(s => !currentIds.Contains(s.Id)))
            .Take(officeCount)
            .ToList();

        return offices.Count == officeCount ? offices : new List<Space>();
    }

    public async Task<bool> IsOfficeFreeAsync(Guid spaceId, DateOnly startDate, DateOnly endDate)
    {
        var from = TurkeyTime.ToUtc(startDate, 0);
        var to = TurkeyTime.ToUtc(endDate.AddDays(1), 0);

        var reserved = await HeldAllocations().AnyAsync(a => a.SpaceId == spaceId && a.StartDate <= endDate && a.EndDate >= startDate);
        var booked = await db.Bookings.AnyAsync(b => b.SpaceId == spaceId && b.Status != BookingStatus.Cancelled
            && b.StartAt < to && b.EndAt > from);

        return !reserved && !booked;
    }

    public async Task LockSpacesAsync(Guid venueId)
    {
        await db.Database.ExecuteSqlAsync(
            $"SELECT 1 FROM \"Spaces\" WHERE \"VenueId\" = {venueId} AND \"Type\" IN ({(int)SpaceType.Desk}, {(int)SpaceType.PrivateOffice}) FOR UPDATE");
    }

    public Task<Guid?> GetReservingCompanyIdAsync(Guid spaceId, DateOnly day)
    {
        return HeldAllocations()
            .Where(a => a.SpaceId == spaceId && a.StartDate <= day && a.EndDate >= day)
            .Select(a => (Guid?)a.Subscription.CompanyId)
            .FirstOrDefaultAsync();
    }

    public async Task<Dictionary<Guid, Guid>> GetReservingCompaniesAsync(List<Guid> spaceIds, DateOnly day)
    {
        var reservations = await HeldAllocations()
            .Where(a => spaceIds.Contains(a.SpaceId) && a.StartDate <= day && a.EndDate >= day)
            .Select(a => new { a.SpaceId, a.Subscription.CompanyId })
            .ToListAsync();

        var result = new Dictionary<Guid, Guid>();
        foreach (var reservation in reservations)
        {
            result[reservation.SpaceId] = reservation.CompanyId;
        }

        return result;
    }

    public Task<bool> HasReservationAsync(Guid spaceId)
    {
        var today = TurkeyTime.Today;
        return HeldAllocations().AnyAsync(a => a.SpaceId == spaceId && a.EndDate >= today);
    }

    public async Task<List<SpaceOptionViewModel>?> GetChangeOptionsAsync(Guid venueId, Guid allocationId)
    {
        var allocation = await FindChangeableAsync(venueId, allocationId);
        if (allocation is null)
        {
            return null;
        }

        var startDate = Max(allocation.StartDate, TurkeyTime.Today);
        var desks = await GetFreeSpacesAsync(venueId, allocation.Space.Type, startDate, allocation.EndDate, allocation.Id);

        return desks
            .Where(s => s.Id != allocation.SpaceId)
            .Select(s => new SpaceOptionViewModel { Id = s.Id, Name = s.Name, ZoneName = s.Zone?.Name })
            .ToList();
    }

    public async Task<ServiceResult> ChangeDeskAsync(Guid userId, Guid venueId, ChangeDeskViewModel model)
    {
        if (!await accessService.IsManagerAsync(userId, venueId))
        {
            return ServiceResult.Fail("Only the venue manager can change reserved spaces.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        await LockSpacesAsync(venueId);

        var allocation = await FindChangeableAsync(venueId, model.AllocationId);
        if (allocation is null)
        {
            return ServiceResult.Fail("This reservation can't be changed.");
        }

        var today = TurkeyTime.Today;
        var startDate = Max(allocation.StartDate, today);
        var desks = await GetFreeSpacesAsync(venueId, allocation.Space.Type, startDate, allocation.EndDate, allocation.Id);
        var desk = desks.FirstOrDefault(s => s.Id == model.SpaceId && s.Id != allocation.SpaceId);
        if (desk is null)
        {
            return ServiceResult.Fail("This space is not free for these dates.");
        }

        var oldDeskName = allocation.Space.Name;
        var isOffice = allocation.Space.Type == SpaceType.PrivateOffice;
        var subscription = allocation.Subscription;

        // The company's bookings on the old desk move with it
        var from = TurkeyTime.ToUtc(startDate, 0);
        var to = TurkeyTime.ToUtc(allocation.EndDate.AddDays(1), 0);
        var bookings = await db.Bookings
            .Where(b => b.SpaceId == allocation.SpaceId && b.CompanyId == subscription.CompanyId
                && b.Status == BookingStatus.Confirmed && b.StartAt >= from && b.StartAt < to)
            .ToListAsync();
        foreach (var booking in bookings)
        {
            booking.TransferredFromSpaceId = booking.SpaceId;
            booking.SpaceId = desk.Id;
            db.BookingActivities.Add(new BookingActivity
            {
                BookingId = booking.Id,
                Type = BookingActivityType.Moved,
                Note = $"{oldDeskName} → {desk.Name} · company desk changed"
            });
            notificationService.Add(booking.UserId, "Your booking was moved",
                $"{oldDeskName} → {desk.Name} at {subscription.Venue.Name} on {TurkeyTime.ToLocal(booking.StartAt):dd.MM.yyyy HH:mm}.");
        }

        // Past days stay on the old desk
        if (allocation.StartDate < today)
        {
            db.DeskAllocations.Add(new DeskAllocation
            {
                SubscriptionId = allocation.SubscriptionId,
                SpaceId = desk.Id,
                StartDate = today,
                EndDate = allocation.EndDate
            });
            allocation.EndDate = today.AddDays(-1);
        }
        else
        {
            allocation.SpaceId = desk.Id;
        }

        var admins = await db.CompanyMemberships.AdminIds(subscription.CompanyId).ToListAsync();
        foreach (var adminId in admins)
        {
            notificationService.Add(adminId, isOffice ? "Office changed" : "Desk changed",
                $"{subscription.Venue.Name} moved your {(isOffice ? "office" : "desk")} {oldDeskName} to {desk.Name} from {startDate:dd.MM.yyyy}.");
        }

        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return ServiceResult.Success();
    }

    // Allocations of subscriptions that still hold their desks
    private IQueryable<DeskAllocation> HeldAllocations()
    {
        return db.DeskAllocations.Where(a =>
            SubscriptionStatuses.Holding.Contains(a.Subscription.Status));
    }

    // Active desks or offices with no reservation and no booking between the dates
    // The ignored subscription's own spaces and bookings don't count
    private async Task<List<Space>> GetFreeSpacesAsync(Guid venueId, SpaceType type, DateOnly startDate, DateOnly endDate,
        Guid? ignoredAllocationId, Guid? ignoredSubscriptionId = null)
    {
        var from = TurkeyTime.ToUtc(startDate, 0);
        var to = TurkeyTime.ToUtc(endDate.AddDays(1), 0);
        if (from < DateTime.UtcNow)
        {
            from = DateTime.UtcNow;
        }

        var held = HeldAllocations();

        return await db.Spaces
            .Include(s => s.Zone)
            .Where(s => s.VenueId == venueId && s.Type == type && !s.IsDeleted && s.Status == SpaceStatus.Active)
            .Where(s => !held.Any(a => a.SpaceId == s.Id && a.Id != ignoredAllocationId
                && a.SubscriptionId != ignoredSubscriptionId
                && a.StartDate <= endDate && a.EndDate >= startDate))
            .Where(s => !db.Bookings.Any(b => b.SpaceId == s.Id && b.Status != BookingStatus.Cancelled
                && (ignoredSubscriptionId == null || b.SubscriptionId != ignoredSubscriptionId)
                && b.StartAt < to && b.EndAt > from))
            .OrderBy(s => s.PositionIndex)
            .ThenBy(s => s.CreatedAt)
            .ToListAsync();
    }

    private Task<DeskAllocation?> FindChangeableAsync(Guid venueId, Guid allocationId)
    {
        var today = TurkeyTime.Today;
        return HeldAllocations()
            .Include(a => a.Space)
            .Include(a => a.Subscription).ThenInclude(s => s.Venue)
            .FirstOrDefaultAsync(a => a.Id == allocationId && a.Subscription.VenueId == venueId && a.EndDate >= today);
    }

    private static DateOnly Max(DateOnly a, DateOnly b) => a > b ? a : b;
}
