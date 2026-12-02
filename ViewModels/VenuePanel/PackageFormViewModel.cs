using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class PackageFormViewModel : IValidatableObject
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Package name is required.")]
    [StringLength(100, ErrorMessage = "Package name can be at most {1} characters long.")]
    [Display(Name = "Package name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Description can be at most {1} characters long.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    // Month options with their prices
    public List<PackagePriceRowViewModel> Prices { get; set; } = new();

    [Required(ErrorMessage = "Color is required.")]
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Please choose a valid color.")]
    [Display(Name = "Color")]
    public string Color { get; set; } = "#0f766e";

    [Range(0, 744, ErrorMessage = "Meeting room hours must be between {1} and {2}.")]
    [Display(Name = "Meeting room hours per month")]
    public int MeetingRoomHoursPerMonth { get; set; }

    [Range(0, 100, ErrorMessage = "Private offices must be between {1} and {2}.")]
    [Display(Name = "Private offices")]
    public int PrivateOfficeCount { get; set; }

    [Range(0, 500, ErrorMessage = "Desk count must be between {1} and {2}.")]
    [Display(Name = "Desks")]
    public int DeskCount { get; set; }

    // Display only: desks in the biggest zone
    public int MaxDeskCount { get; set; }

    // Display only: private offices of the venue
    public int MaxOfficeCount { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MeetingRoomHoursPerMonth == 0 && PrivateOfficeCount == 0 && DeskCount == 0)
        {
            yield return new ValidationResult("A package must include at least one of meeting room hours, private offices or desks.");
        }

        if (Prices.Count == 0)
        {
            yield return new ValidationResult("Add at least one month option.");
        }

        if (Prices.Count > 12)
        {
            yield return new ValidationResult("A package can have at most 12 month options.");
        }

        if (Prices.Select(p => p.Months).Distinct().Count() != Prices.Count)
        {
            yield return new ValidationResult("Each month option can be added only once.");
        }
    }
}
