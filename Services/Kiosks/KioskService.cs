using System.Security.Cryptography;
using CoWorkingHub.Data;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Kiosks;

public class KioskService(AppDbContext db) : IKioskService
{
    private static readonly TimeSpan PairingTime = TimeSpan.FromMinutes(10);
    // A kiosk is online if it was seen in this time
    public static readonly TimeSpan OnlineTime = TimeSpan.FromMinutes(2);

    public async Task<KiosksIndexViewModel> GetIndexAsync(Guid venueId)
    {
        var now = DateTime.UtcNow;
        var kiosks = await db.KioskDevices
            .AsNoTracking()
            .Where(k => k.VenueId == venueId && k.Status != KioskStatus.Revoked)
            .OrderBy(k => k.CreatedAt)
            .ToListAsync();

        // Check-ins of each kiosk today
        var todayStart = TurkeyTime.ToUtc(TurkeyTime.Today, 0);
        var checkInCounts = await db.CheckIns
            .Where(c => c.VenueId == venueId && c.CheckedInAt >= todayStart)
            .GroupBy(c => c.KioskDeviceId)
            .Select(g => new { KioskId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.KioskId, x => x.Count);

        return new KiosksIndexViewModel
        {
            Items = kiosks.Select(k => new KioskItemViewModel
            {
                Id = k.Id,
                Name = k.Name,
                Status = k.Status,
                PairedAt = k.PairedAt is null ? null : TurkeyTime.ToLocal(k.PairedAt.Value),
                LastSeenAt = k.LastSeenAt,
                IsOnline = k.Status == KioskStatus.Active && k.LastSeenAt > now - OnlineTime,
                CheckInsToday = checkInCounts.GetValueOrDefault(k.Id)
            }).ToList()
        };
    }

    public async Task<(ServiceResult Result, string? Code, Guid? KioskId)> CreateAsync(Guid venueId, AddKioskViewModel model)
    {
        var name = model.Name.Trim();
        if (name.Length == 0)
        {
            return (ServiceResult.Fail("Please enter a name."), null, null);
        }

        var kiosk = new KioskDevice { VenueId = venueId, Name = name };
        var code = SetPairingCode(kiosk);
        db.KioskDevices.Add(kiosk);
        await db.SaveChangesAsync();

        return (ServiceResult.Success(), code, kiosk.Id);
    }

    public async Task<(ServiceResult Result, string? Code, string? Name)> NewCodeAsync(Guid venueId, Guid kioskId)
    {
        var kiosk = await db.KioskDevices.FirstOrDefaultAsync(k => k.Id == kioskId && k.VenueId == venueId
            && k.Status != KioskStatus.Revoked);
        if (kiosk is null)
        {
            return (ServiceResult.Fail("Kiosk not found."), null, null);
        }

        // The tablet is unpaired until the new code is entered
        kiosk.Status = KioskStatus.PendingPairing;
        kiosk.DeviceKeyHash = null;
        var code = SetPairingCode(kiosk);
        await db.SaveChangesAsync();

        return (ServiceResult.Success(), code, kiosk.Name);
    }

    public async Task<ServiceResult> RevokeAsync(Guid venueId, Guid kioskId)
    {
        var kiosk = await db.KioskDevices.FirstOrDefaultAsync(k => k.Id == kioskId && k.VenueId == venueId
            && k.Status != KioskStatus.Revoked);
        if (kiosk is null)
        {
            return ServiceResult.Fail("Kiosk not found.");
        }

        kiosk.Status = KioskStatus.Revoked;
        kiosk.DeviceKeyHash = null;
        kiosk.PairingCodeHash = null;
        kiosk.PairingCodeExpiresAt = null;
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }

    public async Task<string?> PairAsync(string code)
    {
        var now = DateTime.UtcNow;
        var hash = KioskCode.Hash(code.Trim());
        var kiosk = await db.KioskDevices.FirstOrDefaultAsync(k => k.Status == KioskStatus.PendingPairing
            && k.PairingCodeHash == hash && k.PairingCodeExpiresAt > now);
        if (kiosk is null)
        {
            return null;
        }

        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        kiosk.DeviceKeyHash = KioskCode.Hash(key);
        kiosk.Status = KioskStatus.Active;
        kiosk.PairedAt = now;
        kiosk.LastSeenAt = now;
        kiosk.PairingCodeHash = null;
        kiosk.PairingCodeExpiresAt = null;
        await db.SaveChangesAsync();

        return $"{kiosk.Id}:{key}";
    }

    public async Task<KioskDevice?> FindByCookieAsync(string? cookie)
    {
        var parts = cookie?.Split(':');
        if (parts is null || parts.Length != 2 || !Guid.TryParse(parts[0], out var kioskId))
        {
            return null;
        }

        var hash = KioskCode.Hash(parts[1]);
        var kiosk = await db.KioskDevices
            .Include(k => k.Venue)
            .FirstOrDefaultAsync(k => k.Id == kioskId && k.Status == KioskStatus.Active && k.DeviceKeyHash == hash);
        if (kiosk is null)
        {
            return null;
        }

        var now = DateTime.UtcNow;
        if (kiosk.LastSeenAt is null || kiosk.LastSeenAt < now.AddMinutes(-1))
        {
            kiosk.LastSeenAt = now;
            await db.SaveChangesAsync();
        }

        return kiosk;
    }

    public Task<KioskDevice?> FindActiveAsync(Guid kioskId)
    {
        return db.KioskDevices
            .Include(k => k.Venue)
            .FirstOrDefaultAsync(k => k.Id == kioskId && k.Status == KioskStatus.Active);
    }

    public async Task<KioskDevice?> FindByCodeAsync(Guid kioskId, string? code)
    {
        var kiosk = await FindActiveAsync(kioskId);

        return kiosk is not null && KioskCode.IsCurrent(kiosk.Id, kiosk.DeviceKeyHash!, code) ? kiosk : null;
    }

    public async Task<KioskDevice?> FindByManualCodeAsync(string? code, Guid? venueId = null)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return null;
        }

        var kiosks = await db.KioskDevices
            .Include(k => k.Venue)
            .Where(k => k.Status == KioskStatus.Active && (venueId == null || k.VenueId == venueId))
            .ToListAsync();

        return kiosks.FirstOrDefault(k => KioskCode.IsCurrent(k.Id, k.DeviceKeyHash!, code));
    }

    private static string SetPairingCode(KioskDevice kiosk)
    {
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        kiosk.PairingCodeHash = KioskCode.Hash(code);
        kiosk.PairingCodeExpiresAt = DateTime.UtcNow.Add(PairingTime);
        return code;
    }
}
