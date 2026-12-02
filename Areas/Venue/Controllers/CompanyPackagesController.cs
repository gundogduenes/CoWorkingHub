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
    public async Task<IActionResult> Index(Guid? edit, bool add)
    {
        var model = await packageService.GetIndexAsync(CurrentVenue.Id);

        // The package form opens in a drawer
        if (edit is not null)
        {
            model.Form = await packageService.GetEditFormAsync(CurrentVenue.Id, edit.Value);
        }
        else if (add)
        {
            model.Form = await packageService.GetNewFormAsync(CurrentVenue.Id);
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(PackageFormViewModel model)
    {
        model.Id = null;
        model.MaxDeskCount = await packageService.GetMaxDeskCountAsync(CurrentVenue.Id);
        model.MaxOfficeCount = await packageService.GetOfficeCountAsync(CurrentVenue.Id);

        if (!ModelState.IsValid)
        {
            return await ShowFormAsync(model);
        }

        var result = await packageService.CreateAsync(User.GetUserId(), CurrentVenue.Id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return await ShowFormAsync(model);
        }

        TempData["Success"] = "The package has been added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, PackageFormViewModel model)
    {
        model.Id = id;
        model.MaxDeskCount = await packageService.GetMaxDeskCountAsync(CurrentVenue.Id);
        model.MaxOfficeCount = await packageService.GetOfficeCountAsync(CurrentVenue.Id);

        if (!ModelState.IsValid)
        {
            return await ShowFormAsync(model);
        }

        var result = await packageService.UpdateAsync(User.GetUserId(), CurrentVenue.Id, id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return await ShowFormAsync(model);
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

    // Shows the Packages page again with the posted form open in the drawer
    private async Task<IActionResult> ShowFormAsync(PackageFormViewModel form)
    {
        var model = await packageService.GetIndexAsync(CurrentVenue.Id);
        model.Form = form;
        return View(nameof(Index), model);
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
