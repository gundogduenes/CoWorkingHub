using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.PaymentMethods;

// Card number and CVC are sent to the provider and never saved
public class AddCardViewModel
{
    [Required(ErrorMessage = "Name on card is required.")]
    [StringLength(100, ErrorMessage = "Name on card can be at most {1} characters long.")]
    [Display(Name = "Name on card")]
    public string HolderName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Card number is required.")]
    [RegularExpression(@"^[\d ]{16,23}$", ErrorMessage = "Please enter a valid card number.")]
    [Display(Name = "Card number")]
    public string CardNumber { get; set; } = string.Empty;

    // MM/YY
    [Required(ErrorMessage = "Expiry date is required.")]
    [RegularExpression(@"^(0[1-9]|1[0-2])\s?/\s?\d{2}$", ErrorMessage = "Please use the MM/YY format.")]
    [Display(Name = "Expiry date")]
    public string Expiry { get; set; } = string.Empty;

    [Required(ErrorMessage = "Security code is required.")]
    [RegularExpression(@"^\d{3}$", ErrorMessage = "Please enter a valid security code.")]
    [Display(Name = "Security code")]
    public string Cvc { get; set; } = string.Empty;

    [Display(Name = "Make this my default card")]
    public bool MakeDefault { get; set; }
}
