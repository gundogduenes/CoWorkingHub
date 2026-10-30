using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Users;
using CoWorkingHub.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CoWorkingHub.Controllers;

[Authorize]
public class AccountController(IAuthService authService, IUserService userService) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(AuthDefaults.RateLimitPolicy)]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await authService.RegisterAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        TempData["Success"] = $"Welcome, {model.FirstName.Trim()}! Your account has been created.";
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(AuthDefaults.RateLimitPolicy)]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await authService.LoginAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            model.Password = string.Empty;
            return View(model);
        }

        return RedirectToLocal(model.ReturnUrl);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await authService.LogoutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var profile = await userService.GetProfileAsync(User.GetUserId());
        if (profile is null)
        {
            await authService.LogoutAsync();
            return RedirectToAction(nameof(Login));
        }

        return View(profile);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var userId = User.GetUserId();

        if (!ModelState.IsValid)
        {
            // Fields that are not posted by the form are filled again.
            var current = await userService.GetProfileAsync(userId);
            model.Email = current?.Email ?? string.Empty;
            model.ActiveSessionCount = current?.ActiveSessionCount ?? 0;
            return View(model);
        }

        var result = await userService.UpdateProfileAsync(userId, model);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
        }
        else
        {
            TempData["Success"] = "Your details have been updated.";
        }

        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = FirstModelError();
            return RedirectToAction(nameof(Profile));
        }

        var result = await authService.ChangePasswordAsync(User.GetUserId(), model);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
        }
        else
        {
            TempData["Success"] = "Your password has been changed. You have been signed out on your other devices.";
        }

        return RedirectToAction(nameof(Profile));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> LogoutAll()
    {
        await authService.LogoutAllAsync(User.GetUserId());
        TempData["Success"] = "You have been signed out on all devices. You can sign in again.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete()
    {
        var result = await userService.DeleteAccountAsync(User.GetUserId());
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Profile));
        }

        TempData["Success"] = "Your account has been closed.";
        return RedirectToAction("Index", "Home");
    }

    // Shown when the user opens a page they are not allowed to see.
    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        TempData["Error"] = "You do not have permission to view this page.";
        return RedirectToAction("Index", "Home");
    }

    // Only local URLs, against open redirects.
    private IActionResult RedirectToLocal(string? returnUrl)
    {
        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        if (User.IsInRole(AppRoles.Admin))
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }

        if (User.IsInRole(AppRoles.VenueStaff))
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Venue" });
        }

        if (User.IsInRole(AppRoles.CompanyAdmin))
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Company" });
        }

        return RedirectToAction("Index", "Home");
    }

    private string FirstModelError() =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault()
        ?? "The form contains invalid information.";
}
