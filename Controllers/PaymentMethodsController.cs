using CoWorkingHub.Services;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Payments;
using CoWorkingHub.ViewModels.PaymentMethods;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CoWorkingHub.Controllers;

// Saved cards of the signed-in user.
[Authorize]
public class PaymentMethodsController(IPaymentMethodService paymentMethodService) : Controller
{
    // The admin cannot act as a customer.
    public override void OnActionExecuting(ActionExecutingContext context)
    {
        if (User.IsInRole(AppRoles.Admin))
        {
            context.Result = RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await paymentMethodService.GetMineAsync(User.GetUserId()));
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var cards = await paymentMethodService.GetMineAsync(User.GetUserId());
        if (!cards.CanAddCard)
        {
            TempData["Error"] = $"You can save at most {cards.MaxCards} cards.";
            return RedirectToAction(nameof(Index));
        }

        return View(new AddCardViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AddCardViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(ClearSecrets(model));
        }

        var (result, _) = await paymentMethodService.AddAsync(User.GetUserId(), model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(ClearSecrets(model));
        }

        TempData["Success"] = "Your card has been saved.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefault(Guid id)
    {
        var result = await paymentMethodService.SetDefaultAsync(User.GetUserId(), id);
        SetResultMessage(result, "Your default card has been changed.");
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await paymentMethodService.DeleteAsync(User.GetUserId(), id);
        SetResultMessage(result, "Your card has been removed.");
        return RedirectToAction(nameof(Index));
    }

    // The security code is never sent back to the page
    private AddCardViewModel ClearSecrets(AddCardViewModel model)
    {
        ModelState.Remove(nameof(AddCardViewModel.Cvc));
        model.Cvc = string.Empty;
        return model;
    }

    private void SetResultMessage(ServiceResult result, string successMessage)
    {
        if (result.Succeeded)
        {
            TempData["Success"] = successMessage;
        }
        else
        {
            TempData["Error"] = result.Error;
        }
    }
}
