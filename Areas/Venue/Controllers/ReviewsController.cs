using CoWorkingHub.Services.Reviews;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

// Customer reviews of the venue; read only.
public class ReviewsController(IReviewService reviewService) : VenuePanelController
{
    [HttpGet]
    public async Task<IActionResult> Index(int? rating, int page = 1)
    {
        return View(await reviewService.GetVenuePanelAsync(CurrentVenue.Id, rating, page));
    }
}
