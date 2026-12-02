using CoWorkingHub.Services.Reviews;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

// Admin: all venue reviews; the admin can delete one.
public class ReviewsController(IReviewService reviewService) : AdminBaseController
{
    [HttpGet]
    public async Task<IActionResult> Index(string? query, int? rating, int page = 1)
    {
        return View(await reviewService.GetAdminListAsync(query, rating, page));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, string? query, int? rating, int page = 1)
    {
        var result = await reviewService.DeleteAsync(id);
        if (result.Succeeded)
        {
            TempData["Success"] = "The review has been deleted.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index), new { query, rating, page });
    }
}
