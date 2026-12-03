using CoWorkingHub.Services.Companies;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

// Admin: companies, view only
public class CompaniesController(ICompanyAdminService companyAdminService) : AdminBaseController
{
    [HttpGet]
    public async Task<IActionResult> Index(string? status, string? query, int page = 1)
    {
        return View(await companyAdminService.GetListAsync(status, query, page));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var model = await companyAdminService.GetDetailsAsync(id);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }
}
