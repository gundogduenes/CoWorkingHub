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
public class CheckInController(ICheckInService checkInService, IKioskService kioskService) : Controller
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

    // The chosen action and the scanned or typed code, in one post
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Submit(CheckInSubmitViewModel model)
    {
        KioskDevice? kiosk = model.Kiosk is null
            ? await kioskService.FindByManualCodeAsync(model.Code)
            : await kioskService.FindByCodeAsync(model.Kiosk.Value, model.Code);
        if (kiosk is null)
        {
            TempData["Error"] = "This code has expired. Please scan the QR code again.";
            return RedirectToAction(nameof(Index));
        }

        var userId = User.GetUserId();
        var (result, success) = model.Action switch
        {
            CheckInAction.In => (await checkInService.CheckInAsync(userId, kiosk.Id), "You are checked in. Welcome!"),
            CheckInAction.Break => (await checkInService.BreakAsync(userId, kiosk.Id), "Enjoy your break."),
            CheckInAction.Back => (await checkInService.BackAsync(userId, kiosk.Id), "Welcome back."),
            CheckInAction.Out => (await checkInService.CheckOutAsync(userId, kiosk.Id), "You are checked out. See you soon!"),
            _ => (ServiceResult.Fail("Please choose an action."), "")
        };

        if (result.Succeeded)
        {
            TempData["Success"] = success;
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }
}
