using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Companies;
using CoWorkingHub.ViewModels.Companies;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Company.Controllers;

public class SettingsController(ICompanyService companyService, IAccountEmailService accountEmailService) : CompanyPanelController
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

    // Emails a code to the company admin; the close dialog counts down from expiresInSeconds
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SendCloseCode()
    {
        var result = await accountEmailService.SendCodeAsync(User.GetUserId(), UserTokenPurpose.CloseCompany);
        if (!result.Succeeded)
        {
            return Json(new { ok = false, error = result.Error });
        }

        return Json(new { ok = true, expiresInSeconds = (int)AccountEmailService.CodeLifetime.TotalSeconds });
    }

    // Called when the code dialog is closed without closing the company
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelCloseCode()
    {
        await accountEmailService.CancelCodeAsync(User.GetUserId(), UserTokenPurpose.CloseCompany);
        return Json(new { ok = true });
    }

    // Called by fetch from the code dialog
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Close(string? code)
    {
        var check = await accountEmailService.UseCodeAsync(User.GetUserId(), UserTokenPurpose.CloseCompany, code);
        if (!check.Succeeded)
        {
            return Json(new { ok = false, error = check.Error });
        }

        var result = await companyService.CloseAsync(CompanyId);
        if (!result.Succeeded)
        {
            return Json(new { ok = false, error = result.Error });
        }

        TempData["Success"] = "The company has been closed.";
        return Json(new { ok = true, redirectUrl = Url.Action("Index", "MyCompany", new { area = "" }) });
    }
}
