using CoWorkingHub.Models.Enums;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Users;
using CoWorkingHub.ViewModels.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CoWorkingHub.Controllers;

[Authorize]
public class AccountController(
    IAuthService authService,
    IAccountEmailService accountEmailService,
    IUserService userService) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register(string? email = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        // Filled in from a staff invitation link
        return View(new RegisterViewModel { Email = email ?? string.Empty });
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

        TempData["Success"] = "Your account has been created. Please verify your email to sign in. We have sent you a link.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> ConfirmEmail(string? token)
    {
        var result = await accountEmailService.ConfirmEmailAsync(token);
        if (result.Succeeded)
        {
            TempData["Success"] = "Your email has been verified. You can sign in now.";
        }
        else
        {
            TempData["Error"] = result.Error;
        }

        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(AuthDefaults.RateLimitPolicy)]
    public async Task<IActionResult> ResendConfirmation(string? email)
    {
        if (!string.IsNullOrWhiteSpace(email))
        {
            await accountEmailService.ResendConfirmationAsync(email);
        }

        TempData["Success"] = "If your account is not verified yet, we have sent a new link.";
        return RedirectToAction(nameof(Login));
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

        var (result, needsVerification) = await authService.LoginAsync(model);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Error!);
            model.Password = string.Empty;
            model.NeedsVerification = needsVerification;
            return View(model);
        }

        return RedirectToLocal(model.ReturnUrl);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View(new ForgotPasswordViewModel());
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(AuthDefaults.RateLimitPolicy)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Same message either way, so registered emails are not revealed
        await accountEmailService.SendPasswordResetAsync(model.Email);
        TempData["Success"] = "If an account exists for this email, we have sent a password reset link.";
        return RedirectToAction(nameof(Login));
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> ResetPassword(string? token)
    {
        if (!await accountEmailService.IsResetTokenValidAsync(token))
        {
            TempData["Error"] = "This link is invalid or has expired.";
            return RedirectToAction(nameof(ForgotPassword));
        }

        return View(new ResetPasswordViewModel { Token = token! });
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting(AuthDefaults.RateLimitPolicy)]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await accountEmailService.ResetPasswordAsync(model);
        if (!result.Succeeded)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(ForgotPassword));
        }

        TempData["Success"] = "Your password has been changed. You can sign in now.";
        return RedirectToAction(nameof(Login));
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
            model.DeleteSummary = current?.DeleteSummary ?? new();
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
    public async Task<IActionResult> SendDeleteCode()
    {
        var userId = User.GetUserId();
        var blockedReason = await userService.GetDeleteBlockedReasonAsync(userId);
        if (blockedReason is not null)
        {
            return Json(new { ok = false, error = blockedReason });
        }

        var result = await accountEmailService.SendCodeAsync(userId, UserTokenPurpose.DeleteAccount);
        if (!result.Succeeded)
        {
            return Json(new { ok = false, error = result.Error });
        }

        // The dialog counts down from this
        return Json(new { ok = true, expiresInSeconds = (int)AccountEmailService.CodeLifetime.TotalSeconds });
    }

    // Called when the code dialog is closed without deleting
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelDeleteCode()
    {
        await accountEmailService.CancelCodeAsync(User.GetUserId(), UserTokenPurpose.DeleteAccount);
        return Json(new { ok = true });
    }

    // Called by fetch from the code dialog
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string? code)
    {
        var userId = User.GetUserId();
        var check = await accountEmailService.UseCodeAsync(userId, UserTokenPurpose.DeleteAccount, code);
        if (!check.Succeeded)
        {
            return Json(new { ok = false, error = check.Error });
        }

        var result = await userService.DeleteAccountAsync(userId);
        if (!result.Succeeded)
        {
            return Json(new { ok = false, error = result.Error });
        }

        TempData["Success"] = "Your account has been closed.";
        return Json(new { ok = true, redirectUrl = Url.Action("Index", "Home") });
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
