using CoWorkingHub.Data;
using CoWorkingHub.Hubs;
using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Kiosks;

public class KioskScreenService(AppDbContext db, IHubContext<KioskHub> hubContext) : IKioskScreenService
{
    public async Task ShowScanAsync(KioskDevice kiosk, Guid userId, CheckInAction action, ServiceResult result)
    {
        KioskCode.Renew(kiosk.Id);

        // Only the first name, the screen is in a public place
        var firstName = await db.Users.Where(u => u.Id == userId).Select(u => u.FirstName).FirstAsync();
        var insideCount = await db.CheckIns.CountAsync(c => c.VenueId == kiosk.VenueId && c.CheckedOutAt == null);

        await hubContext.Clients.Group(KioskHub.GroupName(kiosk.Id)).SendAsync("scan", new
        {
            success = result.Succeeded,
            firstName,
            action = action.ToString(),
            error = result.Error,
            insideCount
        });
    }
}
