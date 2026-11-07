using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.CheckIns;
using CoWorkingHub.Services.Kiosks;
using CoWorkingHub.ViewModels.Kiosk;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CoWorkingHub.Controllers;

// The screen on the venue's tablet; the tablet is known by its cookie, not by a sign-in
[AllowAnonymous]
public class KioskController(IKioskService kioskService, ICheckInService checkInService) : Controller
{
    public const string KioskCookie = "KioskDevice";

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var kiosk = await kioskService.FindByCookieAsync(Request.Cookies[KioskCookie]);
        if (kiosk is null)
        {
            return View("Pair", new KioskPairViewModel());
        }

        var (code, secondsLeft) = KioskCode.Current(kiosk.Id, kiosk.DeviceKeyHash!);
        return View(new KioskScreenViewModel
        {
            VenueName = kiosk.Venue.Name,
            KioskName = kiosk.Name,
            District = kiosk.Venue.District,
            City = kiosk.Venue.City,
            QrSvg = QrSvg.Create(GetScanUrl(kiosk.Id, code)),
            ManualCode = code,
            SecondsLeft = secondsLeft,
            InsideCount = await checkInService.GetInsideCountAsync(kiosk.VenueId)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(AuthDefaults.RateLimitPolicy)]
    public async Task<IActionResult> Pair(KioskPairViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var cookie = await kioskService.PairAsync(model.Code);
        if (cookie is null)
        {
            ModelState.AddModelError(string.Empty, "The code is wrong or expired.");
            return View(model);
        }

        Response.Cookies.Append(KioskCookie, cookie, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            IsEssential = true,
            Expires = DateTimeOffset.UtcNow.AddYears(1)
        });

        return RedirectToAction(nameof(Index));
    }

    // Called by kiosk.js when the code changes
    [HttpGet]
    public async Task<IActionResult> Code()
    {
        var kiosk = await kioskService.FindByCookieAsync(Request.Cookies[KioskCookie]);
        if (kiosk is null)
        {
            Response.Cookies.Delete(KioskCookie);
            return Unauthorized();
        }

        var (code, secondsLeft) = KioskCode.Current(kiosk.Id, kiosk.DeviceKeyHash!);
        return Json(new
        {
            qrSvg = QrSvg.Create(GetScanUrl(kiosk.Id, code)),
            manualCode = code,
            secondsLeft,
            insideCount = await checkInService.GetInsideCountAsync(kiosk.VenueId)
        });
    }

    private string GetScanUrl(Guid kioskId, string code)
    {
        return Url.Action("Scan", "CheckIn", new { kiosk = kioskId, code }, Request.Scheme)!;
    }
}
