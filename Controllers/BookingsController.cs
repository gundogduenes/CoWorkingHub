using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Bookings;
using CoWorkingHub.ViewModels.Bookings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace CoWorkingHub.Controllers;

// Bookings of the signed-in user.
[Authorize]
public class BookingsController(IBookingService bookingService) : Controller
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
    public async Task<IActionResult> Index(string? tab)
    {
        return View(await bookingService.GetMineAsync(User.GetUserId(), tab));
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

        return View(model);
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
