using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Bookings;
using CoWorkingHub.Services.CheckIns;
using CoWorkingHub.Services.Reviews;
using CoWorkingHub.ViewModels.Bookings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CoWorkingHub.Controllers;

// Bookings of the signed-in user.
[Authorize]
public class BookingsController(IBookingService bookingService, ICheckInService checkInService, IReviewService reviewService) : Controller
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
    public async Task<IActionResult> Index(string? tab, int page = 1)
    {
        var userId = User.GetUserId();
        var model = await bookingService.GetMineAsync(userId, tab, page);
        await reviewService.SetBookingReviewsAsync(model.Items);

        // The check-in box on the next booking card
        model.CheckIn = await checkInService.GetPageAsync(userId);
        model.CheckInOpensAt = model.NextBooking?.StartAt - CheckInService.EarlyCheckIn;

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create(Guid spaceId, DateOnly? date)
    {
        var model = await bookingService.GetFormAsync(User.GetUserId(), spaceId, date);
        if (model is null)
        {
            return NotFound();
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(BookingRequestViewModel request)
    {
        var userId = User.GetUserId();

        // New card fields are checked only when no saved card is chosen
        if (request.PayWithCompany || request.PaymentMethodId is not null)
        {
            foreach (var key in ModelState.Keys.Where(k => k.StartsWith("NewCard.")).ToList())
            {
                ModelState.Remove(key);
            }
        }

        if (ModelState.IsValid)
        {
            var (result, bookingId) = await bookingService.CreateAsync(userId, request);
            if (result.Succeeded)
            {
                TempData["Success"] = "Your booking is confirmed.";
                return RedirectToAction(nameof(Details), new { id = bookingId });
            }

            ModelState.AddModelError(string.Empty, result.Error!);
        }

        // The page is built again with the free hours of that day
        var model = await bookingService.GetFormAsync(userId, request.SpaceId, request.Date);
        if (model is null)
        {
            return NotFound();
        }

        model.StartHour = request.StartHour;
        model.Hours = request.Hours;
        model.Months = request.Months;
        model.PayWithCompany = request.PayWithCompany && model.Company is not null;
        if (!request.PayWithCompany)
        {
            model.PaymentMethodId = request.PaymentMethodId;
        }

        model.SaveCard = request.SaveCard;
        if (!request.PayWithCompany && request.PaymentMethodId is null && request.NewCard is not null)
        {
            ModelState.Remove("NewCard.Cvc");
            request.NewCard.Cvc = string.Empty;
            model.NewCard = request.NewCard;
        }

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var model = await bookingService.GetDetailsAsync(User.GetUserId(), id);
        if (model is null)
        {
            return NotFound();
        }

        await reviewService.SetBookingReviewsAsync(new List<BookingListItemViewModel> { model });
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Review(Guid id, int rating, string? comment, string? returnUrl)
    {
        var result = await reviewService.AddVenueReviewAsync(User.GetUserId(), id, rating, comment);
        if (result.Succeeded)
        {
            TempData["Success"] = "Thanks for your review.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        // The venue page form comes back to the venue page
        if (Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(Guid id)
    {
        var result = await bookingService.CancelAsync(User.GetUserId(), id);
        if (result.Succeeded)
        {
            TempData["Success"] = "Your booking has been cancelled.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
