using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

[VenueManagerOnly]
public class WorkingHoursController(IVenueSettingsService settingsService) : VenuePanelController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await settingsService.GetWorkingHoursAsync(CurrentVenue.Id));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(WorkingHoursViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await settingsService.UpdateWorkingHoursAsync(User.GetUserId(), CurrentVenue.Id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = "Working hours have been updated.";
        return RedirectToAction(nameof(Index));
    }
}
