using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class ManualCheckInViewModel
{
    [Required(ErrorMessage = "Please enter the customer's email.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter the code on the kiosk screen.")]
    public string Code { get; set; } = string.Empty;
}
