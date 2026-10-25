using System.ComponentModel.DataAnnotations;
using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class SpaceFormViewModel
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "Space name is required.")]
    [StringLength(100, ErrorMessage = "Space name can be at most {1} characters long.")]
    [Display(Name = "Space name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Type")]
    public SpaceType Type { get; set; } = SpaceType.Desk;

    [Display(Name = "Zone")]
    public Guid? ZoneId { get; set; }

    [Range(1, 500, ErrorMessage = "Capacity must be between {1} and {2}.")]
    [Display(Name = "Capacity")]
    public int Capacity { get; set; } = 1;

    [Range(typeof(decimal), "0.01", "100000", ErrorMessage = "Hourly price must be between {1} and {2}.")]
    [Display(Name = "Hourly price")]
    public decimal HourlyPrice { get; set; }

    [Display(Name = "Who can book")]
    public CustomerAccess Access { get; set; } = CustomerAccess.Everyone;

    [Range(1, 24, ErrorMessage = "Minimum booking must be between {1} and {2} hours.")]
    [Display(Name = "Minimum booking (hours)")]
    public int MinBookingHours { get; set; } = 1;

    // Empty = no limit
    [Range(1, 24, ErrorMessage = "Maximum booking must be between {1} and {2} hours.")]
    [Display(Name = "Maximum booking (hours)")]
    public int? MaxBookingHours { get; set; }

    [StringLength(2000, ErrorMessage = "Description can be at most {1} characters long.")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Display(Name = "Photos")]
    public List<IFormFile> NewPhotos { get; set; } = new();

    public List<string> RemovePhotoUrls { get; set; } = new();

    public string? CoverPhotoUrl { get; set; }

    // Display only
    public List<string> PhotoUrls { get; set; } = new();
    public List<ZoneOptionViewModel> ZoneOptions { get; set; } = new();
}
