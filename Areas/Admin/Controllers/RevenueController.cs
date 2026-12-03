using CoWorkingHub.Services;
using CoWorkingHub.Services.Reports;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

public class RevenueController(IRevenueService revenueService) : AdminBaseController
{
    // Default range: this month until today
    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to, int page = 1)
    {
        var today = TurkeyTime.Today;
        var start = from ?? TurkeyTime.StartOfMonth(today);
        var end = to ?? today;

        if (start > end)
        {
            TempData["Error"] = "The start date can't be after the end date.";
            start = TurkeyTime.StartOfMonth(today);
            end = today;
        }

        return View(await revenueService.GetRevenueAsync(start, end, page));
    }
}
