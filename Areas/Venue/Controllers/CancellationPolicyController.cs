using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

[VenueManagerOnly]
public class CancellationPolicyController(IVenueSettingsService settingsService) : VenuePanelController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await settingsService.GetCancellationPolicyAsync(CurrentVenue.Id);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CancellationPolicyViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await settingsService.UpdateCancellationPolicyAsync(User.GetUserId(), CurrentVenue.Id, model);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
        }
        else
        {
            TempData["Success"] = "Cancellation policy has been updated.";
        }

        return RedirectToAction(nameof(Index));
    }
}
