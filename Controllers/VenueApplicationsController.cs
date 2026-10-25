using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.VenueApplications;
using CoWorkingHub.ViewModels.VenueApplications;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CoWorkingHub.Controllers;

// Venue applications of the signed-in user.
[Authorize]
public class VenueApplicationsController(IVenueApplicationService applicationService) : Controller
{
    // 15 photos of 5 MB each, plus the form fields.
    private const long MaxRequestSize = 80 * 1024 * 1024;

    // The admin cannot act as a customer.
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (User.IsInRole(AppRoles.Admin))
        {
            context.Result = RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Index(ApplicationStatus? status)
    {
        return View(await applicationService.GetMineAsync(User.GetUserId(), status));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var blockedReason = await applicationService.GetApplyBlockedReasonAsync(User.GetUserId());
        if (blockedReason is not null)
        {
            TempData["Error"] = blockedReason;
            return RedirectToAction(nameof(Index));
        }

        return View("Form", new VenueApplicationFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
    public async Task<IActionResult> Create(VenueApplicationFormViewModel model)
    {
        model.Id = null;
        model.PhotoUrls = new();

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var result = await applicationService.CreateAsync(User.GetUserId(), model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        TempData["Success"] = model.Submit ? "Your application has been submitted." : "Draft saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id)
    {
        var model = await applicationService.GetForEditAsync(User.GetUserId(), id);
        if (model is null)
        {
            return NotFound();
        }

        if (!IsEditable(model))
        {
            TempData["Error"] = "This application can no longer be edited.";
            return RedirectToAction(nameof(Index));
        }

        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(MaxRequestSize)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxRequestSize)]
    public async Task<IActionResult> Edit(Guid id, VenueApplicationFormViewModel model)
    {
        var saved = await applicationService.GetForEditAsync(User.GetUserId(), id);
        if (saved is null)
        {
            return NotFound();
        }

        // Display fields are not posted, so they are filled from the saved application.
        model.Id = id;
        model.PhotoUrls = saved.PhotoUrls;
        model.Status = saved.Status;
        model.ReviewNote = saved.ReviewNote;

        if (!ModelState.IsValid)
        {
            return View("Form", model);
        }

        var result = await applicationService.UpdateAsync(User.GetUserId(), id, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        TempData["Success"] = model.Submit ? "Your application has been submitted." : "Draft saved.";
        return RedirectToAction(nameof(Index));
    }

    private static bool IsEditable(VenueApplicationFormViewModel model) =>
        model.Status is ApplicationStatus.Draft or ApplicationStatus.RevisionRequested;
}
