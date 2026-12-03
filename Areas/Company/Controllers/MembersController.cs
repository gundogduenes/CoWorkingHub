using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Companies;
using CoWorkingHub.ViewModels.CompanyPanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Company.Controllers;

public class MembersController(ICompanyService companyService) : CompanyPanelController
{
    [HttpGet]
    public async Task<IActionResult> Index(int page = 1)
    {
        return View(await companyService.GetMembersAsync(User.GetUserId(), CompanyId, page));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetLimit(SpendingLimitViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstError();
            return RedirectToAction(nameof(Index));
        }

        var result = await companyService.SetLimitAsync(CompanyId, model.Id, model.MonthlySpendingLimit);
        return Back(result, "The spending limit has been saved.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MakeAdmin(Guid id)
    {
        var result = await companyService.MakeAdminAsync(CompanyId, id);
        return Back(result, "The member is now an admin.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MakeEmployee(Guid id)
    {
        var result = await companyService.MakeEmployeeAsync(CompanyId, id);
        return Back(result, "The admin is now an employee.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove(Guid id)
    {
        var result = await companyService.RemoveAsync(User.GetUserId(), CompanyId, id);
        return Back(result, "The member has been removed.");
    }
}
