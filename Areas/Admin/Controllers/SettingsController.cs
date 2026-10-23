using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Settings;
using CoWorkingHub.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

// Commission settings of the platform.
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class SettingsController(IPlatformSettingsService settingsService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await settingsService.GetAsync());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(PlatformSettingsViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await settingsService.UpdateAsync(model);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
        }
        else
        {
            TempData["Success"] = "Commission rates have been updated.";
        }

        return RedirectToAction(nameof(Index));
    }
}
