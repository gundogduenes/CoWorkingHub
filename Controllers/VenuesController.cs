using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Catalog;
using CoWorkingHub.ViewModels.Catalog;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Controllers;

// Venue search and venue pages, open to everyone.
public class VenuesController(ICatalogService catalogService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] VenueSearchViewModel search)
    {
        return View(await catalogService.SearchAsync(search));
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        Guid? userId = User.Identity?.IsAuthenticated == true ? User.GetUserId() : null;
        var model = await catalogService.GetVenuePageAsync(id, userId, User.IsInRole(AppRoles.Admin));
        if (model is null)
        {
            return NotFound();
        }

        model.CanSubscribe = !model.IsPreview && User.IsInRole(AppRoles.CompanyAdmin);
        return View(model);
    }
}
