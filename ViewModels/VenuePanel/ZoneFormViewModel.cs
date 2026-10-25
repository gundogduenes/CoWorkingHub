using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class ZoneFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Zone name is required.")]
    [StringLength(100, ErrorMessage = "Zone name can be at most {1} characters long.")]
    [Display(Name = "Zone name")]
    public string Name { get; set; } = string.Empty;
}
