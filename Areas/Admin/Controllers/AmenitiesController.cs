using CoWorkingHub.Services;
using CoWorkingHub.Services.Amenities;
using CoWorkingHub.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

// Amenities venues can choose
public class AmenitiesController(IAmenityService amenityService) : AdminBaseController
{
    [HttpGet]
    public async Task<IActionResult> Index(Guid? edit, bool add)
    {
        var model = await amenityService.GetIndexAsync();

        // The amenity form opens in a drawer
        if (edit is not null)
        {
            model.Form = await amenityService.GetEditFormAsync(edit.Value);
        }
        else if (add)
        {
            model.Form = new AmenityFormViewModel();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AmenityFormViewModel model)
    {
        model.Id = null;
        if (!ModelState.IsValid)
        {
            return await ShowFormAsync(model);
        }

        var result = await amenityService.CreateAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return await ShowFormAsync(model);
        }

        TempData["Success"] = "The amenity has been added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, AmenityFormViewModel model)
    {
        model.Id = id;
        if (!ModelState.IsValid)
        {
            return await ShowFormAsync(model);
        }

        var result = await amenityService.UpdateAsync(id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return await ShowFormAsync(model);
        }

        TempData["Success"] = "The amenity has been saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        var result = await amenityService.SetActiveAsync(id, false);
        return Back(result, "The amenity has been deactivated.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Activate(Guid id)
    {
        var result = await amenityService.SetActiveAsync(id, true);
        return Back(result, "The amenity has been activated.");
    }

    // Shows the Amenities page again with the posted form open in the drawer
    private async Task<IActionResult> ShowFormAsync(AmenityFormViewModel form)
    {
        var model = await amenityService.GetIndexAsync();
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
