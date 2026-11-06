using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.Account;

public class LoginViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    // No password rules at sign-in
    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    // Only local URLs are used
    public string? ReturnUrl { get; set; }

    // Right password, email not verified: the view shows the resend form
    public bool NeedsVerification { get; set; }
}
