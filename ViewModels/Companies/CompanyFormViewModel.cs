using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.Companies;

public class CompanyFormViewModel
{
    [Required(ErrorMessage = "Company name is required.")]
    [StringLength(100, ErrorMessage = "Company name can be at most {1} characters long.")]
    [Display(Name = "Company name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tax number is required.")]
    [RegularExpression(@"^\d{10}$", ErrorMessage = "Tax number must be 10 digits.")]
    [Display(Name = "Tax number")]
    public string TaxNumber { get; set; } = string.Empty;
}
