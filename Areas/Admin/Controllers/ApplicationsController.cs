using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.VenueApplications;
using CoWorkingHub.ViewModels.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

// Admin: review venue applications.
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class ApplicationsController(IVenueApplicationReviewService reviewService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(ApplicationStatus? status)
    {
        return View(await reviewService.GetListAsync(status));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var model = await reviewService.GetDetailsAsync(id);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(Guid id)
    {
        var result = await reviewService.ApproveAsync(id, User.GetUserId());
        SetResultMessage(result, "The application has been approved and the venue has been created.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RequestRevision(ApplicationReviewViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return InvalidNote(model.Id);
        }

        var result = await reviewService.RequestRevisionAsync(model.Id, User.GetUserId(), model.Note);
        SetResultMessage(result, "The application has been sent back to the applicant for revision.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(ApplicationReviewViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return InvalidNote(model.Id);
        }

        var result = await reviewService.RejectAsync(model.Id, User.GetUserId(), model.Note);
        SetResultMessage(result, "The application has been rejected.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    private IActionResult InvalidNote(Guid id)
    {
        TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
        return RedirectToAction(nameof(Details), new { id });
    }

    private void SetResultMessage(ServiceResult result, string successMessage)
    {
        if (result.Succeeded)
        {
            TempData["Success"] = successMessage;
        }
        else
        {
            TempData["Error"] = result.Error;
        }
    }
}
