using CoWorkingHub.Services;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class RevenueController(IRevenueService revenueService) : Controller
{
    // Default range: this month until today
    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? from, DateOnly? to)
    {
        var today = TurkeyTime.Today;
        var start = from ?? new DateOnly(today.Year, today.Month, 1);
        var end = to ?? today;

        if (start > end)
        {
            TempData["Error"] = "The start date can't be after the end date.";
            start = new DateOnly(today.Year, today.Month, 1);
            end = today;
        }

        return View(await revenueService.GetRevenueAsync(start, end));
    }
}
