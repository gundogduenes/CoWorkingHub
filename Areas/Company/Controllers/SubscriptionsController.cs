using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.ViewModels.CompanyPanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Company.Controllers;

public class SubscriptionsController(ISubscriptionService subscriptionService) : CompanyPanelController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await subscriptionService.GetCompanyListAsync(CompanyId));
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid packageId, int? months)
    {
        var model = await subscriptionService.GetSubscribeFormAsync(CompanyId, packageId, months);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SubscribeViewModel model)
    {
        var result = await subscriptionService.SubscribeAsync(User.GetUserId(), CompanyId, model);
        if (result.Succeeded)
        {
            TempData["Success"] = "Your subscription has started.";
            return RedirectToAction(nameof(Index));
        }

        // The form is filled again with the posted choices
        var form = await subscriptionService.GetSubscribeFormAsync(CompanyId, model.PackageId, model.Months);
        if (form is null)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        form.ZoneId = model.ZoneId;
        form.OfficeIds = model.OfficeIds;
        form.PaymentMethodId = model.PaymentMethodId;
        form.AutoRenew = model.AutoRenew;
        ModelState.AddModelError(string.Empty, result.Error!);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AutoRenew(Guid id, bool enabled)
    {
        var result = await subscriptionService.SetAutoRenewAsync(CompanyId, id, enabled);
        if (result.Succeeded)
        {
            TempData["Success"] = enabled ? "Auto renew is on." : "Auto renew is off. The subscription ends on its end date.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Change(Guid id)
    {
        var model = await subscriptionService.GetChangeOptionsAsync(CompanyId, id);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> ChangeConfirm(Guid id, Guid packageId, int months)
    {
        var model = await subscriptionService.GetChangeConfirmAsync(CompanyId, id, packageId, months);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeConfirm(ChangeConfirmViewModel model)
    {
        var result = await subscriptionService.ChangePackageAsync(User.GetUserId(), CompanyId, model);
        if (result.Succeeded)
        {
            TempData["Success"] = "Your package has been changed.";
            return RedirectToAction(nameof(Index));
        }

        var form = await subscriptionService.GetChangeConfirmAsync(CompanyId, model.SubscriptionId, model.PackageId, model.Months);
        if (form is null)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        form.ZoneId = model.ZoneId;
        form.OfficeIds = model.OfficeIds;
        form.PaymentMethodId = model.PaymentMethodId;
        form.AutoRenew = model.AutoRenew;
        ModelState.AddModelError(string.Empty, result.Error!);
        return View(form);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelScheduled(Guid id)
    {
        var result = await subscriptionService.CancelScheduledAsync(CompanyId, id);
        if (result.Succeeded)
        {
            TempData["Success"] = "The scheduled package was cancelled.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Index));
    }
}
