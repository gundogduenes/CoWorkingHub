using CoWorkingHub.Services;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

public class SpacesController(ISpaceService spaceService, IVenueSettingsService settingsService) : VenuePanelController
{
    // 10 photos of 5 MB each, plus the form fields
    private const long MaxRequestSize = 60 * 1024 * 1024;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await spaceService.GetIndexAsync(CurrentVenue.Id, CurrentVenue.IsManager));
    }

    [HttpGet]
    [VenueManagerOnly]
    public async Task<IActionResult> Create(Guid? zoneId)
    {
        return View("Form", await spaceService.GetNewFormAsync(CurrentVenue.Id, zoneId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [VenueManagerOnly]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
    public async Task<IActionResult> Create(SpaceFormViewModel model)
    {
        model.Id = null;
        model.PhotoUrls = new();
        model.ZoneOptions = await spaceService.GetZoneOptionsAsync(CurrentVenue.Id);

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var result = await spaceService.CreateAsync(User.GetUserId(), CurrentVenue.Id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        TempData["Success"] = "The space has been added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    [VenueManagerOnly]
    public async Task<IActionResult> Edit(Guid id)
    {
        var model = await spaceService.GetEditFormAsync(CurrentVenue.Id, id);
        if (model is null)
        {
            return NotFound();
        }

        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [VenueManagerOnly]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
    public async Task<IActionResult> Edit(Guid id, SpaceFormViewModel model)
    {
        // Saved photos are not posted, so they are read again
        model.Id = id;
        model.PhotoUrls = await spaceService.GetPhotoUrlsAsync(CurrentVenue.Id, id);
        model.ZoneOptions = await spaceService.GetZoneOptionsAsync(CurrentVenue.Id);

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var result = await spaceService.UpdateAsync(User.GetUserId(), CurrentVenue.Id, id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        TempData["Success"] = "The space has been updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [VenueManagerOnly]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await spaceService.DeleteAsync(User.GetUserId(), CurrentVenue.Id, id);
        SetMessage(result, "The space has been deleted.");
        await CheckSetupAsync(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetMaintenance(MaintenanceViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        var result = await spaceService.SetMaintenanceAsync(CurrentVenue.Id, model.Id, model.Note);
        SetMessage(result, "The space is now under maintenance.");
        await CheckSetupAsync(result);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EndMaintenance(Guid id)
    {
        var result = await spaceService.EndMaintenanceAsync(CurrentVenue.Id, id);
        SetMessage(result, "The space is open for bookings again.");
        return RedirectToAction(nameof(Index));
    }

    private async Task CheckSetupAsync(ServiceResult result)
    {
        if (result.Succeeded && await settingsService.TakeOfflineIfIncompleteAsync(CurrentVenue.Id))
        {
            TempData["Error"] = VenueOfflineMessage;
        }
    }

    private void SetMessage(ServiceResult result, string success)
    {
        if (result.Succeeded)
        {
            TempData["Success"] = success;
        }
        else
        {
            TempData["Error"] = result.Error;
        }
    }
}
