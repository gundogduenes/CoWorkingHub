using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Companies;
using CoWorkingHub.ViewModels.CompanyPanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Company.Controllers;

public class InvitationsController(IInvitationService invitationService) : CompanyPanelController
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        return View(await invitationService.GetForCompanyAsync(CompanyId));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "Form")] InviteMemberViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstError();
            return RedirectToAction(nameof(Index));
        }

        var result = await invitationService.InviteAsync(User.GetUserId(), CompanyId, model);
        return Back(result, "The invitation has been sent.");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var result = await invitationService.CancelAsync(CompanyId, id);
        return Back(result, "The invitation has been cancelled.");
    }
}
