using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services;
using CoWorkingHub.Services.Reviews;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.Admin;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

// Admin: venues, suspension and manager assignment.
public class VenuesController(IVenueAdminService venueAdminService, IReviewService reviewService) : AdminBaseController
{
    [HttpGet]
    public async Task<IActionResult> Index(VenueStatus? status, string? query, int page = 1)
    {
        return View(await venueAdminService.GetListAsync(status, query, page));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var model = await venueAdminService.GetDetailsAsync(id);
        if (model is null)
        {
            return NotFound();
        }

        model.ReviewSummary = await reviewService.GetVenueSummaryAsync(id);
        model.StarCounts = await reviewService.GetStarCountsAsync(id);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Suspend(SuspendVenueViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return RedirectToAction(nameof(Details), new { id = model.Id });
        }

        var result = await venueAdminService.SuspendAsync(model.Id, model.Reason);
        SetResultMessage(result, "The venue has been suspended.");
        return RedirectToAction(nameof(Details), new { id = model.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Unsuspend(Guid id)
    {
        var result = await venueAdminService.UnsuspendAsync(id);
        SetResultMessage(result, "The suspension has been lifted.");
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MakeManager(Guid id, Guid staffId)
    {
        var result = await venueAdminService.MakeManagerAsync(id, staffId);
        SetResultMessage(result, "The staff member is now a manager.");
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
