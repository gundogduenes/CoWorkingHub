using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Reports;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

// Admin panel home page.
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class DashboardController(IRevenueService revenueService) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(await revenueService.GetDashboardAsync());
    }
}
