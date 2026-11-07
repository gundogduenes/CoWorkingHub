using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.CheckIns;
using CoWorkingHub.Services.Kiosks;
using CoWorkingHub.ViewModels.CheckIns;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Controllers;

// Check in and out by scanning the kiosk QR code on this page
[Authorize]
public class CheckInController(
    ICheckInService checkInService,
    IKioskService kioskService,
    IKioskScreenService kioskScreenService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await checkInService.GetPageAsync(User.GetUserId()));
    }

    // The QR opened with the phone's own camera; the action is chosen on the page
    [HttpGet]
    public IActionResult Scan()
    {
        return RedirectToAction(nameof(Index));
    }

    // The chosen action and the scanned or typed code, in one post.
    // The result is shown on the kiosk screen; the phone only shows errors.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(CheckInSubmitViewModel model)
    {
        var userId = User.GetUserId();
        KioskDevice? kiosk = model.Kiosk is null
            ? await kioskService.FindByManualCodeAsync(model.Code)
            : await kioskService.FindByCodeAsync(model.Kiosk.Value, model.Code);
        if (kiosk is null)
        {
            var expired = ServiceResult.Fail("This code has expired. Please scan the QR code again.");

            // A scanned QR names its kiosk, so the warning is shown there too
            var scannedKiosk = model.Kiosk is null ? null : await kioskService.FindActiveAsync(model.Kiosk.Value);
            if (scannedKiosk is not null)
            {
                await kioskScreenService.ShowScanAsync(scannedKiosk, userId, model.Action, expired);
            }

            TempData["Error"] = expired.Error;
            return RedirectToAction(nameof(Index));
        }

        var result = model.Action switch
        {
            CheckInAction.In => await checkInService.CheckInAsync(userId, kiosk.Id),
            CheckInAction.Break => await checkInService.BreakAsync(userId, kiosk.Id),
            CheckInAction.Back => await checkInService.BackAsync(userId, kiosk.Id),
            CheckInAction.Out => await checkInService.CheckOutAsync(userId, kiosk.Id),
            _ => ServiceResult.Fail("Please choose an action.")
        };

        await kioskScreenService.ShowScanAsync(kiosk, userId, model.Action, result);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }
}
