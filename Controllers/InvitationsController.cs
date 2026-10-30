using CoWorkingHub.Services;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Companies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Controllers;

// Company invitations sent to the signed-in user
[Authorize]
public class InvitationsController(IInvitationService invitationService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(AppRoles.Admin))
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }

        return View(await invitationService.GetMineAsync(User.GetUserId()));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(Guid id)
    {
        var result = await invitationService.AcceptAsync(User.GetUserId(), id);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        TempData["Success"] = "You have joined the company.";
        return RedirectToAction("Index", "MyCompany");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(Guid id)
    {
        var result = await invitationService.RejectAsync(User.GetUserId(), id);
        SetMessage(result, "The invitation has been rejected.");
        return RedirectToAction(nameof(Index));
    }

    private void SetMessage(ServiceResult result, string success)
    {
        if (result.Succeeded)
        {
            TempData["Success"] = success;
        }
        else
        {
            TempData["Error"] = result.Error;
        }
    }
}
