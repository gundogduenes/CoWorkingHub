using CoWorkingHub.Services.Companies;
using CoWorkingHub.ViewModels.Companies;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Company.Controllers;

public class SettingsController(ICompanyService companyService) : CompanyPanelController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var model = await companyService.GetSettingsAsync(CompanyId);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CompanyFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await companyService.UpdateSettingsAsync(CompanyId, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = "The company details have been saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close()
    {
        var result = await companyService.CloseAsync(CompanyId);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "The company has been closed.";
        return RedirectToAction("Index", "MyCompany", new { area = "" });
    }
}
