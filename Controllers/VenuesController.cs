using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Catalog;
using CoWorkingHub.Services.Companies;
using CoWorkingHub.Services.Reviews;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.ViewModels.Catalog;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Controllers;

// Venue search and venue pages, open to everyone.
public class VenuesController(
    ICatalogService catalogService,
    ICompanyService companyService,
    ISubscriptionService subscriptionService,
    IReviewService reviewService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] VenueSearchViewModel search)
    {
        var model = await catalogService.SearchAsync(search);

        // Average rating on each card
        var ratings = await reviewService.GetVenueSummariesAsync(model.Venues.Select(v => v.Id).ToList());
        foreach (var venue in model.Venues)
        {
            if (ratings.TryGetValue(venue.Id, out var rating))
            {
                venue.AverageRating = rating.AverageRating;
                venue.ReviewCount = rating.ReviewCount;
            }
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id, int? rating, DateOnly? date)
    {
        Guid? userId = User.Identity?.IsAuthenticated == true ? User.GetUserId() : null;
        var model = await catalogService.GetVenuePageAsync(id, userId, User.IsInRole(AppRoles.Admin), date);
        if (model is null)
        {
            return NotFound();
        }

        model.ReviewSummary = await reviewService.GetVenueSummaryAsync(id);
        model.StarCounts = await reviewService.GetStarCountsAsync(id);
        model.ReviewRating = rating is >= 1 and <= 5 ? rating : null;
        model.Reviews = await reviewService.GetVenueReviewsAsync(id, model.ReviewRating);
        if (userId is not null && !User.IsInRole(AppRoles.Admin))
        {
            model.ReviewableBooking = await reviewService.GetReviewableBookingAsync(userId.Value, id);
        }
        model.CanSubscribe = !model.IsPreview && User.IsInRole(AppRoles.CompanyAdmin);

        // A company that already subscribes here sees its plan instead of Subscribe
        if (model.CanSubscribe && userId is not null)
        {
            var company = await companyService.GetAdminCompanyAsync(userId.Value);
            if (company is not null)
            {
                model.CompanySubscription = await subscriptionService.GetVenueSubscriptionAsync(company.Value.Id, id);
            }
        }
        return View(model);
    }
}
