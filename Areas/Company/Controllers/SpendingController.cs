using CoWorkingHub.Services.Companies;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Company.Controllers;

public class SpendingController(ICompanyService companyService) : CompanyPanelController
{
    [HttpGet]
    public async Task<IActionResult> Index(DateOnly? month)
    {
        return View(await companyService.GetSpendingAsync(CompanyId, month));
    }
}
