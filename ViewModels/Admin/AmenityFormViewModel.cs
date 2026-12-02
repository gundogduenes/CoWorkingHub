using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.Admin;

public class AmenityFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Amenity name is required.")]
    [StringLength(50, ErrorMessage = "Amenity name can be at most {1} characters long.")]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose an icon.")]
    [Display(Name = "Icon")]
    public string Icon { get; set; } = string.Empty;
}
