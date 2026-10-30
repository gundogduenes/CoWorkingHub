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

    [Range(1, 12, ErrorMessage = "Duration must be between {1} and {2} months.")]
    [Display(Name = "Duration")]
    public int DurationMonths { get; set; } = 1;

    // Total price for the whole duration
    [Range(typeof(decimal), "0.01", "10000000", ErrorMessage = "Price must be between {1} and {2}.")]
    [Display(Name = "Price")]
    public decimal Price { get; set; }

    [Required(ErrorMessage = "Color is required.")]
    [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessage = "Please choose a valid color.")]
    [Display(Name = "Color")]
    public string Color { get; set; } = "#0f766e";

    [Range(0, 744, ErrorMessage = "Meeting room hours must be between {1} and {2}.")]
    [Display(Name = "Meeting room hours per month")]
    public int MeetingRoomHoursPerMonth { get; set; }

    [Range(0, 744, ErrorMessage = "Private office hours must be between {1} and {2}.")]
    [Display(Name = "Private office hours per month")]
    public int PrivateOfficeHoursPerMonth { get; set; }

    [Range(0, 500, ErrorMessage = "Desk count must be between {1} and {2}.")]
    [Display(Name = "Desks")]
    public int DeskCount { get; set; }

    // Display only: desks in the biggest zone
    public int MaxDeskCount { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MeetingRoomHoursPerMonth == 0 && PrivateOfficeHoursPerMonth == 0 && DeskCount == 0)
        {
            yield return new ValidationResult("A package must include at least one of meeting room hours, private office hours or desks.");
        }
    }
}
