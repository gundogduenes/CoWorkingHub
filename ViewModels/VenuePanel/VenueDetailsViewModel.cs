using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class VenueDetailsViewModel
{
    [Required(ErrorMessage = "Venue name is required.")]
    [StringLength(100, ErrorMessage = "Venue name can be at most {1} characters long.")]
    [Display(Name = "Venue name")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(4000, MinimumLength = 30, ErrorMessage = "Description must be between {2} and {1} characters long.")]
    [Display(Name = "Description")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Address is required.")]
    [StringLength(255, ErrorMessage = "Address can be at most {1} characters long.")]
    [Display(Name = "Address")]
    public string Address { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose a city.")]
    [Display(Name = "City")]
    public string City { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please choose a district.")]
    [Display(Name = "District")]
    public string District { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone is required.")]
    [Phone(ErrorMessage = "Please enter a valid phone number.")]
    [StringLength(20, ErrorMessage = "Phone can be at most {1} characters long.")]
    [Display(Name = "Phone")]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(100, ErrorMessage = "Email can be at most {1} characters long.")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    public List<Guid> AmenityIds { get; set; } = new();

    [StringLength(100, ErrorMessage = "Network name can be at most {1} characters long.")]
    [Display(Name = "Network name")]
    public string? WifiName { get; set; }

    [Display(Name = "Speed")]
    public int? WifiSpeedMbps { get; set; }

    [StringLength(100, ErrorMessage = "Wi-Fi password can be at most {1} characters long.")]
    [Display(Name = "Password")]
    public string? WifiPassword { get; set; }

    // Pin on the map, optional
    [Range(35.5, 42.5, ErrorMessage = "Please pick a location in Türkiye.")]
    public double? Latitude { get; set; }

    [Range(25.5, 45.0, ErrorMessage = "Please pick a location in Türkiye.")]
    public double? Longitude { get; set; }

    [Display(Name = "Photos")]
    public List<IFormFile> NewPhotos { get; set; } = new();

    public List<string> RemovePhotoUrls { get; set; } = new();

    // Saved photos in the order the manager dragged them
    public List<string> PhotoOrder { get; set; } = new();

    // Display only
    public List<string> PhotoUrls { get; set; } = new();
}
