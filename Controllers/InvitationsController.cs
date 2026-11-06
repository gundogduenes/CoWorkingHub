using CoWorkingHub.Services;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Companies;
using CoWorkingHub.Services.Venues;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Controllers;

// Company and staff invitations sent to the signed-in user
[Authorize]
public class InvitationsController(
    IInvitationService invitationService,
    IStaffService staffService,
    IAuthService authService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (User.IsInRole(AppRoles.Admin))
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }

        var model = await invitationService.GetMineAsync(User.GetUserId());
        model.StaffItems = await staffService.GetMyInvitationsAsync(User.GetUserId());
        return View(model);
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

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AcceptStaff(Guid id)
    {
        var userId = User.GetUserId();
        var result = await staffService.AcceptInvitationAsync(userId, id);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index));
        }

        // Adds the venue staff role to the cookie
        await authService.RefreshClaimsAsync(userId);
        TempData["Success"] = "You have joined the venue staff.";
        return RedirectToAction("Index", "Dashboard", new { area = "Venue" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectStaff(Guid id)
    {
        var result = await staffService.RejectInvitationAsync(User.GetUserId(), id);
        SetMessage(result, "The invitation has been declined.");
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
