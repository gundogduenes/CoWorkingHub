using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.Admin;

public class SuspendVenueViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Please write a reason.")]
    [StringLength(1000, ErrorMessage = "The reason can be at most {1} characters long.")]
    [Display(Name = "Reason")]
    public string Reason { get; set; } = string.Empty;
}
