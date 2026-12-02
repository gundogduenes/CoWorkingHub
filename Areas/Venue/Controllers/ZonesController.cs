using CoWorkingHub.Services;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

// Zone changes are made on the Spaces page
[VenueManagerOnly]
public class ZonesController(IZoneService zoneService, IVenueSettingsService settingsService) : VenuePanelController
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ZoneFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return BackWithError();
        }

        var result = await zoneService.CreateAsync(User.GetUserId(), CurrentVenue.Id, model.Name);
        return Back(result, "The zone has been added.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rename(ZoneFormViewModel model)
    {
        if (!ModelState.IsValid || model.Id is null)
        {
            return BackWithError();
        }

        var result = await zoneService.RenameAsync(User.GetUserId(), CurrentVenue.Id, model.Id.Value, model.Name);
        return Back(result, "The zone has been renamed.", model.Id);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await zoneService.DeleteAsync(User.GetUserId(), CurrentVenue.Id, id);
        if (result.Succeeded && await settingsService.TakeOfflineIfIncompleteAsync(CurrentVenue.Id))
        {
            TempData["Error"] = VenueOfflineMessage;
            return RedirectToAction("Index", "Spaces");
        }

        return Back(result, "The zone has been deleted.");
    }

    // Zone tabs are dragged into a new order on the Spaces page
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reorder(List<Guid> ids, Guid? returnZoneId, bool returnNoZone)
    {
        var result = await zoneService.ReorderAsync(User.GetUserId(), CurrentVenue.Id, ids);
        return Back(result, null, returnZoneId, returnNoZone);
    }

    // zoneId / noZone = the tab to open again
    private IActionResult Back(ServiceResult result, string? success, Guid? zoneId = null, bool noZone = false)
    {
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
        }
        else if (success is not null)
        {
            TempData["Success"] = success;
        }

        if (noZone)
        {
            return RedirectToAction("Index", "Spaces", new { noZone = true });
        }

        return RedirectToAction("Index", "Spaces", new { zone = zoneId });
    }

    private IActionResult BackWithError()
    {
        TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault()
            ?? "The zone name is not valid.";
        return RedirectToAction("Index", "Spaces");
    }
}
