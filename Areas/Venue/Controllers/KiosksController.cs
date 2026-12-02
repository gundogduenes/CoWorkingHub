using CoWorkingHub.Services;
using CoWorkingHub.Services.Kiosks;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

public class KiosksController(IKioskService kioskService) : VenuePanelController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await kioskService.GetIndexAsync(CurrentVenue.Id);

        // The pairing code is shown only once
        if (TempData["PairingCode"] is string code)
        {
            model.PairingCode = code;
            model.PairingDeviceName = TempData["PairingDeviceName"] as string;
            model.PairingKioskId = TempData["PairingKioskId"] as Guid?;
            model.PairingExpiresAt = TurkeyTime.Now.AddMinutes(10);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AddKioskViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Please enter a name of at most 100 characters.";
            return RedirectToAction(nameof(Index));
        }

        var (result, code, kioskId) = await kioskService.CreateAsync(CurrentVenue.Id, model);
        if (result.Succeeded)
        {
            TempData["PairingCode"] = code;
            TempData["PairingKioskId"] = kioskId;
            TempData["PairingDeviceName"] = model.Name.Trim();
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> NewCode(Guid id)
    {
        var (result, code, name) = await kioskService.NewCodeAsync(CurrentVenue.Id, id);
        if (result.Succeeded)
        {
            TempData["PairingCode"] = code;
            TempData["PairingKioskId"] = id;
            TempData["PairingDeviceName"] = name;
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Revoke(Guid id)
    {
        var result = await kioskService.RevokeAsync(CurrentVenue.Id, id);
        if (result.Succeeded)
        {
            TempData["Success"] = "The kiosk has been revoked.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }
}
