using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Companies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Admin.Controllers;

// Admin: companies, view only
[Area("Admin")]
[Authorize(Roles = AppRoles.Admin)]
public class CompaniesController(ICompanyAdminService companyAdminService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? status, string? query)
    {
        return View(await companyAdminService.GetListAsync(status, query));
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
