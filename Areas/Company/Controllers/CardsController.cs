using CoWorkingHub.Services.Payments;
using CoWorkingHub.ViewModels.PaymentMethods;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Company.Controllers;

// Cards of the company, used for subscriptions and company bookings
public class CardsController(IPaymentMethodService paymentMethodService) : CompanyPanelController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await paymentMethodService.GetCompanyCardsAsync(CompanyId));
    }

    [HttpGet]
    public async Task<IActionResult> Create(string? returnUrl)
    {
        var cards = await paymentMethodService.GetCompanyCardsAsync(CompanyId);
        if (!cards.CanAddCard)
        {
            TempData["Error"] = $"You can save at most {cards.MaxCards} cards.";
            return RedirectToAction(nameof(Index));
        }

        ViewData["ReturnUrl"] = returnUrl;
        return View(new AddCardViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AddCardViewModel model, string? returnUrl)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
        {
            return View(ClearSecrets(model));
        }

        var result = await paymentMethodService.AddCompanyCardAsync(CompanyId, model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(ClearSecrets(model));
        }

        TempData["Success"] = "The card has been saved.";
        if (Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefault(Guid id)
    {
        var result = await paymentMethodService.SetCompanyDefaultAsync(CompanyId, id);
        return Back(result, "The default card has been changed.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var result = await paymentMethodService.DeleteCompanyCardAsync(CompanyId, id);
        return Back(result, "The card has been removed.");
    }

    // The security code is never sent back to the page
    private AddCardViewModel ClearSecrets(AddCardViewModel model)
    {
        ModelState.Remove(nameof(AddCardViewModel.Cvc));
        model.Cvc = string.Empty;
        return model;
    }
}
