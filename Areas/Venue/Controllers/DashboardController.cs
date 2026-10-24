using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Venues;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

public class DashboardController(IVenueSettingsService settingsService, IVenueAccessService accessService)
    : VenuePanelController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await settingsService.GetDashboardAsync(CurrentVenue.Id);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    // Venue picker: remembers the chosen venue in a cookie
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Select(Guid venueId)
    {
        var chosen = await accessService.GetCurrentAsync(User.GetUserId(), venueId);
        if (chosen is null || chosen.Id != venueId)
        {
            TempData["Error"] = "You are not a staff member of this venue.";
            return RedirectToAction(nameof(Index));
        }

        Response.Cookies.Append(CurrentVenueCookie, venueId.ToString(), new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = Request.IsHttps,
            Expires = DateTimeOffset.UtcNow.AddDays(30)
        });

        return RedirectToAction(nameof(Index));
    }
}
