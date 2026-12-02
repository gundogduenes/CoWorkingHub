using CoWorkingHub.Services.Reports;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

// Admin panel home page.
public class DashboardController(IRevenueService revenueService) : AdminBaseController
{
    public async Task<IActionResult> Index()
    {
        return View(await revenueService.GetDashboardAsync());
    }
}
