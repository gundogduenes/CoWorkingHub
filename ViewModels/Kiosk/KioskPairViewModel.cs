using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.Kiosk;

public class KioskPairViewModel
{
    [Required(ErrorMessage = "Please enter the pairing code.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "The code has 6 digits.")]
    public string Code { get; set; } = string.Empty;
}
