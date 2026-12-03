using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.CheckIns;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

public class CheckInsController(ICheckInService checkInService) : VenuePanelController
{
    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? date, int page = 1)
    {
        return View(await checkInService.GetVenueListAsync(CurrentVenue.Id, date, page));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ManualCheckIn(ManualCheckInViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        var result = await checkInService.ManualCheckInAsync(CurrentVenue.Id, User.GetUserId(), model);
        if (result.Succeeded)
        {
            TempData["Success"] = "The customer is checked in.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut(Guid id)
    {
        var result = await checkInService.StaffCheckOutAsync(CurrentVenue.Id, User.GetUserId(), id);
        if (result.Succeeded)
        {
            TempData["Success"] = "The customer is checked out.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }
}
