using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.Account;

public class ProfileViewModel
{
    [Required(ErrorMessage = "First name is required.")]
    [StringLength(100, ErrorMessage = "First name can be at most {1} characters long.")]
    [Display(Name = "First name")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [StringLength(100, ErrorMessage = "Last name can be at most {1} characters long.")]
    [Display(Name = "Last name")]
    public string LastName { get; set; } = string.Empty;

    // Display only: the email cannot be changed, and the service ignores it even if it is posted by the form.
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [StringLength(20, ErrorMessage = "Phone can be at most {1} characters long.")]
    [Display(Name = "Phone")]
    public string? Phone { get; set; }

    // Display only: for the "You are currently signed in on X devices" text.
    public int ActiveSessionCount { get; set; }
}
