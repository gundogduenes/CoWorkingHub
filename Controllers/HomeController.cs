using System.Security.Claims;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Catalog;
using CoWorkingHub.Services.Contact;
using CoWorkingHub.Services.Reviews;
using CoWorkingHub.ViewModels;
using CoWorkingHub.ViewModels.Contact;
using CoWorkingHub.ViewModels.Home;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CoWorkingHub.Controllers;

// Home, about, contact and error page.
public class HomeController(ICatalogService catalogService, IReviewService reviewService, IContactService contactService) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(new HomeIndexViewModel
        {
            Cities = await catalogService.GetCitiesAsync(),
            PopularVenues = await catalogService.GetPopularVenuesAsync(6),
            ReviewSummary = await reviewService.GetAllVenuesSummaryAsync(),
            FeaturedReviews = await reviewService.GetFeaturedAsync(8)
        });
    }

    public IActionResult About()
    {
        return View();
    }

    [HttpGet]
    public IActionResult Contact()
    {
        var model = new ContactViewModel();
        // Signed-in users don't have to type their name and email
        if (User.Identity?.IsAuthenticated == true)
        {
            model.FullName = User.FindFirstValue(ClaimTypes.Name) ?? "";
            model.Email = User.FindFirstValue(ClaimTypes.Email) ?? "";
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(AuthDefaults.RateLimitPolicy)]
    public async Task<IActionResult> Contact(ContactViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Guid? userId = User.Identity?.IsAuthenticated == true ? User.GetUserId() : null;
        await contactService.SendAsync(model, userId);
        TempData["Success"] = "Thanks! We received your message and will get back to you soon.";
        return RedirectToAction(nameof(Contact));
    }

    public IActionResult Privacy()
    {
        return View();
    }

    public IActionResult Cookies()
    {
        return View();
    }

    public IActionResult Terms()
    {
        return View();
    }
}
