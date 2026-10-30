using CoWorkingHub.Services;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

// Packages that companies subscribe to
[VenueManagerOnly]
public class CompanyPackagesController(IPackageService packageService) : VenuePanelController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await packageService.GetIndexAsync(CurrentVenue.Id));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        return View("Form", await packageService.GetNewFormAsync(CurrentVenue.Id));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PackageFormViewModel model)
    {
        model.Id = null;
        model.MaxDeskCount = await packageService.GetMaxDeskCountAsync(CurrentVenue.Id);

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var result = await packageService.CreateAsync(User.GetUserId(), CurrentVenue.Id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        TempData["Success"] = "The package has been added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var model = await packageService.GetEditFormAsync(CurrentVenue.Id, id);
        if (model is null)
        {
            return NotFound();
        }

        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, PackageFormViewModel model)
    {
        model.Id = id;
        model.MaxDeskCount = await packageService.GetMaxDeskCountAsync(CurrentVenue.Id);

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var result = await packageService.UpdateAsync(User.GetUserId(), CurrentVenue.Id, id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        TempData["Success"] = "The package has been saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        var result = await packageService.SetActiveAsync(User.GetUserId(), CurrentVenue.Id, id, false);
        return Back(result, "The package has been deactivated.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(Guid id)
    {
        var result = await packageService.SetActiveAsync(User.GetUserId(), CurrentVenue.Id, id, true);
        return Back(result, "The package has been activated.");
    }

    private IActionResult Back(ServiceResult result, string success)
    {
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
