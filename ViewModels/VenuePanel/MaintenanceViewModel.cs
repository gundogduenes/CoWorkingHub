using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class MaintenanceViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Please write a short note.")]
    [StringLength(100, ErrorMessage = "The note can be at most {1} characters long.")]
    [Display(Name = "Note")]
    public string Note { get; set; } = string.Empty;
}
