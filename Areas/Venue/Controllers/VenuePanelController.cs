using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Venues;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CoWorkingHub.Areas.Venue.Controllers;

// Base of the venue panel pages: finds the chosen venue and the user's role there
[Area("Venue")]
[Authorize]
public abstract class VenuePanelController : Controller
{
    protected const string CurrentVenueCookie = "CurrentVenue";
    protected const string VenueOfflineMessage = "Your venue is offline now. Add a zone and a bookable space to go live again.";

    protected CurrentVenueViewModel CurrentVenue { get; private set; } = default!;

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (User.IsInRole(AppRoles.Admin))
        {
            context.Result = RedirectToAction("Index", "Dashboard", new { area = "Admin" });
            return;
        }

        var accessService = HttpContext.RequestServices.GetRequiredService<IVenueAccessService>();
        Guid? preferredVenueId = Guid.TryParse(Request.Cookies[CurrentVenueCookie], out var id) ? id : null;

        var current = await accessService.GetCurrentAsync(User.GetUserId(), preferredVenueId);
        if (current is null)
        {
            TempData["Error"] = "You are not a staff member of any venue.";
            context.Result = RedirectToAction("Index", "Home", new { area = "" });
            return;
        }

        var managerOnly = context.ActionDescriptor.EndpointMetadata.OfType<VenueManagerOnlyAttribute>().Any();
        if (managerOnly && !current.IsManager)
        {
            TempData["Error"] = "Only the venue manager can open this page.";
            context.Result = RedirectToAction("Index", "Dashboard");
            return;
        }

        CurrentVenue = current;
        ViewData["CurrentVenue"] = current;

        await next();
    }
}
