using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

public class SubscribersController(ISubscriptionService subscriptionService, IDeskAllocationService deskService)
    : VenuePanelController
{
    [HttpGet]
    public async Task<IActionResult> Index(string? tab, string? query, int page = 1)
    {
        return View(await subscriptionService.GetVenueSubscribersAsync(CurrentVenue.Id, tab, query, CurrentVenue.IsManager, page));
    }

    // Desks for the change desk dialog
    [HttpGet]
    [VenueManagerOnly]
    public async Task<IActionResult> FreeDesks(Guid id)
    {
        var options = await deskService.GetChangeOptionsAsync(CurrentVenue.Id, id);
        if (options is null)
        {
            return NotFound();
        }

        return Json(options);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [VenueManagerOnly]
    public async Task<IActionResult> ChangeDesk(ChangeDeskViewModel model)
    {
        var result = await deskService.ChangeDeskAsync(User.GetUserId(), CurrentVenue.Id, model);
        if (result.Succeeded)
        {
            TempData["Success"] = "The desk has been changed.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index), new { tab = model.Tab, query = model.Query });
    }
}
