using CoWorkingHub.Services;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Companies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CoWorkingHub.Areas.Company.Controllers;

// Base of the company panel pages: only company admins, checked in the database on every request
[Area("Company")]
[Authorize]
public abstract class CompanyPanelController : Controller
{
    protected Guid CompanyId { get; private set; }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (User.IsInRole(AppRoles.Admin))
        {
            context.Result = RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            return;
        }

        var companyService = HttpContext.RequestServices.GetRequiredService<ICompanyService>();
        var company = await companyService.GetAdminCompanyAsync(User.GetUserId());
        if (company is null)
        {
            TempData["Error"] = "Only company admins can open the company panel.";
            context.Result = RedirectToAction("Index", "MyCompany", new { area = "" });
            return;
        }

        CompanyId = company.Value.Id;
        ViewData["CompanyName"] = company.Value.Name;
        await next();
    }

    protected IActionResult Back(ServiceResult result, string success)
    {
        if (result.Succeeded)
        {
            TempData["Success"] = success;
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction("Index");
    }

    protected string FirstError() => ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
}
