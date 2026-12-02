using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Bookings;
using CoWorkingHub.ViewModels.VenuePanel;
using Microsoft.AspNetCore.Mvc;

namespace CoWorkingHub.Areas.Venue.Controllers;

public class BookingsController(IVenueBookingService venueBookingService, IBookingService bookingService)
    : VenuePanelController
{
    [HttpGet]
    public async Task<IActionResult> Index(string? tab, DateOnly? date, string? query, int page = 1)
    {
        var model = await venueBookingService.GetListAsync(CurrentVenue.Id, CurrentVenue.IsManager, tab, date, query, page);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [VenueManagerOnly]
    public async Task<IActionResult> Cancel(CancelBookingViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
        }
        else
        {
            var result = await bookingService.CancelByVenueAsync(CurrentVenue.Id, model.Id, model.Reason);
            if (result.Succeeded)
            {
                TempData["Success"] = "The booking has been cancelled and fully refunded.";
            }
            else
            {
                TempData["Error"] = result.Error;
            }
        }

        return RedirectToAction(nameof(Index), new { tab = model.Tab, date = model.Date?.ToString("yyyy-MM-dd"), query = model.Query, page = model.Page });
    }

    // Booking details and timeline for the drawer
    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var model = await venueBookingService.GetDetailsAsync(CurrentVenue.Id, id);
        if (model is null)
        {
            return NotFound();
        }

        return PartialView("_BookingDetails", model);
    }

    // Spaces for the move dialog
    [HttpGet]
    public async Task<IActionResult> TransferOptions(Guid id)
    {
        var options = await venueBookingService.GetTransferOptionsAsync(CurrentVenue.Id, id);
        if (options is null)
        {
            return NotFound();
        }

        return Json(options);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Transfer(TransferBookingViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
        }
        else
        {
            var result = await venueBookingService.TransferAsync(CurrentVenue.Id, User.GetUserId(), model.Id, model.TargetSpaceId!.Value);
            if (result.Succeeded)
            {
                TempData["Success"] = "The booking has been moved.";
            }
            else
            {
                TempData["Error"] = result.Error;
            }
        }

        return RedirectToAction(nameof(Index), new { tab = model.Tab, date = model.Date?.ToString("yyyy-MM-dd"), query = model.Query, page = model.Page });
    }
}
