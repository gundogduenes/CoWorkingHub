using CoWorkingHub.Services.Reports;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

[VenueManagerOnly]
public class RevenueController(IVenueRevenueService revenueService) : VenuePanelController
{
    [HttpGet]
    public async Task<IActionResult> Index(string? period, int page = 1)
    {
        return View(await revenueService.GetRevenueAsync(CurrentVenue.Id, period, page));
    }
}
