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
    public async Task<IActionResult> Index(Guid? zone, bool noZone, Guid? edit, bool add)
    {
        var model = await spaceService.GetIndexAsync(CurrentVenue.Id, CurrentVenue.IsManager);
        model.ActiveZoneId = zone;
        model.ActiveNoZone = noZone;

        // The space form opens in a drawer, only for managers
        if (CurrentVenue.IsManager && edit is not null)
        {
            model.Form = await spaceService.GetEditFormAsync(CurrentVenue.Id, edit.Value);
            if (model.Form is not null)
            {
                model.ActiveZoneId = model.Form.ZoneId;
                model.ActiveNoZone = model.Form.ZoneId is null;
            }
        }
        else if (CurrentVenue.IsManager && add)
        {
            model.Form = await spaceService.GetNewFormAsync(CurrentVenue.Id, zone);
        }

        return View(model);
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
            return await ShowFormAsync(model);
        }

        var result = await spaceService.CreateAsync(User.GetUserId(), CurrentVenue.Id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return await ShowFormAsync(model);
        }

        TempData["Success"] = model.Quantity == 1 ? "The space has been added." : $"{model.Quantity} spaces have been added.";
        return BackToIndex(model.ZoneId, model.ZoneId is null);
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
            return await ShowFormAsync(model);
        }

        var result = await spaceService.UpdateAsync(User.GetUserId(), CurrentVenue.Id, id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return await ShowFormAsync(model);
        }

        TempData["Success"] = "The space has been updated.";
        return BackToIndex(model.ZoneId, model.ZoneId is null);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [VenueManagerOnly]
    public async Task<IActionResult> Delete(Guid id, Guid? returnZoneId, bool returnNoZone)
    {
        var result = await spaceService.DeleteAsync(User.GetUserId(), CurrentVenue.Id, id);
        SetMessage(result, "The space has been deleted.");
        await CheckSetupAsync(result);
        return BackToIndex(returnZoneId, returnNoZone);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetMaintenance(MaintenanceViewModel model, Guid? returnZoneId, bool returnNoZone)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return BackToIndex(returnZoneId, returnNoZone);
        }

        var result = await spaceService.SetMaintenanceAsync(CurrentVenue.Id, model.Id, model.Note);
        SetMessage(result, "The space is now under maintenance.");
        await CheckSetupAsync(result);
        return BackToIndex(returnZoneId, returnNoZone);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EndMaintenance(Guid id, Guid? returnZoneId, bool returnNoZone)
    {
        var result = await spaceService.EndMaintenanceAsync(CurrentVenue.Id, id);
        SetMessage(result, "The space is open for bookings again.");
        return BackToIndex(returnZoneId, returnNoZone);
    }

    // Shows the Spaces page again with the posted form open in the drawer
    private async Task<IActionResult> ShowFormAsync(SpaceFormViewModel form)
    {
        var model = await spaceService.GetIndexAsync(CurrentVenue.Id, CurrentVenue.IsManager);
        model.Form = form;
        model.ActiveZoneId = form.ZoneId;
        model.ActiveNoZone = form.ZoneId is null;
        return View(nameof(Index), model);
    }

    private IActionResult BackToIndex(Guid? zoneId, bool noZone)
    {
        if (noZone)
        {
            return RedirectToAction(nameof(Index), new { noZone = true });
        }

        return RedirectToAction(nameof(Index), new { zone = zoneId });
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
