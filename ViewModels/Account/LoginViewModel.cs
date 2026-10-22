using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.Account;

public class LoginViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    // Password rules are not checked at sign-in; it only needs to be non-empty.
    [Required(ErrorMessage = "Password is required.")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    // Page to return to after sign-in. The controller only redirects to local URLs.
    public string? ReturnUrl { get; set; }
}
