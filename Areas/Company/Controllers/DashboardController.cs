using CoWorkingHub.Services.Companies;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Company.Controllers;

public class DashboardController(ICompanyService companyService) : CompanyPanelController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await companyService.GetDashboardAsync(CompanyId);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }
}
