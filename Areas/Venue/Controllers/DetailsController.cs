using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

// Venue details and photos
[VenueManagerOnly]
public class DetailsController(IVenueSettingsService settingsService) : VenuePanelController
{
    // 15 photos of 5 MB each, plus the form fields
    private const long MaxRequestSize = 80 * 1024 * 1024;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await settingsService.GetDetailsAsync(CurrentVenue.Id);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
    public async Task<IActionResult> Index(VenueDetailsViewModel model)
    {
        // Saved photos are not posted, so they are read again
        var saved = await settingsService.GetDetailsAsync(CurrentVenue.Id);
        if (saved is null)
        {
            return NotFound();
        }

        model.PhotoUrls = saved.PhotoUrls;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await settingsService.UpdateDetailsAsync(User.GetUserId(), CurrentVenue.Id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = "Venue details have been updated.";
        return RedirectToAction(nameof(Index));
    }
}
