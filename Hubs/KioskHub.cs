using CoWorkingHub.Controllers;
using CoWorkingHub.Services.Kiosks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace CoWorkingHub.Hubs;

// Live connection of a kiosk screen; the server sends it the scans done at it
[AllowAnonymous]
public class KioskHub(IKioskService kioskService) : Hub
{
    public override async Task OnConnectedAsync()
    {
        var cookie = Context.GetHttpContext()?.Request.Cookies[KioskController.KioskCookie];
        var kiosk = await kioskService.FindByCookieAsync(cookie);
        if (kiosk is null)
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(kiosk.Id));
        await base.OnConnectedAsync();
    }

    public static string GroupName(Guid kioskId) => $"kiosk-{kioskId}";
}
