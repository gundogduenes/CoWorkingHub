using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.Admin;

// Note for a revision request or a rejection
public class ApplicationReviewViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Please write a note for the applicant.")]
    [StringLength(2000, ErrorMessage = "The note can be at most {1} characters long.")]
    [Display(Name = "Note to the applicant")]
    public string Note { get; set; } = string.Empty;
}
