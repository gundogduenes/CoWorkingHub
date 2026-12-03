using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Notifications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Controllers;

// Notifications of the signed-in user.
[Authorize]
public class NotificationsController(INotificationService notificationService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        return View(await notificationService.GetAndMarkReadAsync(User.GetUserId(), page));
    }

    // Called when the header dropdown is opened
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkAllRead()
    {
        await notificationService.MarkAllReadAsync(User.GetUserId());
        return NoContent();
    }
}
