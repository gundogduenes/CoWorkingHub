using CoWorkingHub.Services;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

public class StaffController(IStaffService staffService) : VenuePanelController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await staffService.GetIndexAsync(User.GetUserId(), CurrentVenue.Id, CurrentVenue.IsManager));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [VenueManagerOnly]
    public async Task<IActionResult> Invite(AddStaffViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return RedirectToAction(nameof(Index));
        }

        var result = await staffService.InviteAsync(User.GetUserId(), CurrentVenue.Id, model.Email);
        return Back(result, "The invitation has been sent.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [VenueManagerOnly]
    public async Task<IActionResult> CancelInvitation(Guid id)
    {
        var result = await staffService.CancelInvitationAsync(User.GetUserId(), CurrentVenue.Id, id);
        return Back(result, "The invitation has been cancelled.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [VenueManagerOnly]
    public async Task<IActionResult> MakeManager(Guid id)
    {
        var result = await staffService.MakeManagerAsync(User.GetUserId(), CurrentVenue.Id, id);
        return Back(result, "The staff member is now a manager.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [VenueManagerOnly]
    public async Task<IActionResult> MakeStaff(Guid id)
    {
        var result = await staffService.MakeStaffAsync(User.GetUserId(), CurrentVenue.Id, id);
        return Back(result, "The manager is now a staff member.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [VenueManagerOnly]
    public async Task<IActionResult> Remove(Guid id)
    {
        var result = await staffService.RemoveAsync(User.GetUserId(), CurrentVenue.Id, id);
        return Back(result, "The staff member has been removed.");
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
