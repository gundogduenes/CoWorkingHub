using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class AddKioskViewModel
{
    [Required(ErrorMessage = "Please enter a name.")]
    [MaxLength(100, ErrorMessage = "The name can be at most 100 characters.")]
    public string Name { get; set; } = string.Empty;
}
