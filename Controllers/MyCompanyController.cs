using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Companies;
using CoWorkingHub.ViewModels.Companies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Controllers;

// The user's company on the site; adding a company makes the user its admin
[Authorize]
public class MyCompanyController(ICompanyService companyService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(AppRoles.Admin))
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }

        return View(await companyService.GetMineAsync(User.GetUserId()));
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new CompanyFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CompanyFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await companyService.CreateAsync(User.GetUserId(), model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = "Your company has been added.";
        return RedirectToAction("Index", "Dashboard", new { area = "Company" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Leave()
    {
        var result = await companyService.LeaveAsync(User.GetUserId());
        if (result.Succeeded)
        {
            TempData["Success"] = "You have left the company.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }
}
