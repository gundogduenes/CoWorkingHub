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
    public async Task<IActionResult> Create(Guid packageId)
    {
        var model = await subscriptionService.GetSubscribeFormAsync(CompanyId, packageId);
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
        var form = await subscriptionService.GetSubscribeFormAsync(CompanyId, model.PackageId);
        if (form is null)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        form.ZoneId = model.ZoneId;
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
}
