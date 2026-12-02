using System.ComponentModel.DataAnnotations;
using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Contact;

public class ContactViewModel : IValidatableObject
{
    // Options of the Subject select
    public static readonly string[] Subjects = ["Booking", "Corporate packages", "Venue application", "Account and login", "Other"];

    [Required(ErrorMessage = "Full name is required.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Full name must be at least 3 characters.")]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(256, ErrorMessage = "Email can be at most {1} characters long.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [RegularExpression(@"^0(\s*[0-9]){10}$", ErrorMessage = "Phone number must be 11 digits and start with 0.")]
    [Display(Name = "Phone")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Please choose a subject.")]
    [Display(Name = "Subject")]
    public string? Subject { get; set; }

    [Display(Name = "User type")]
    public ContactUserType UserType { get; set; } = ContactUserType.Individual;

    [Required(ErrorMessage = "Your message is required.")]
    [StringLength(2000, MinimumLength = 10, ErrorMessage = "Your message must be at least 10 characters.")]
    [Display(Name = "Your message")]
    public string Message { get; set; } = string.Empty;

    public bool Consent { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Subject is not null && !Subjects.Contains(Subject))
        {
            yield return new ValidationResult("Please choose a subject.", [nameof(Subject)]);
        }

        if (!Enum.IsDefined(UserType))
        {
            yield return new ValidationResult("Please choose a user type.", [nameof(UserType)]);
        }

        // [Required] does not work for a checkbox
        if (!Consent)
        {
            yield return new ValidationResult("Check the consent box to continue.", [nameof(Consent)]);
        }
    }
}
