namespace CoWorkingHub.ViewModels.Admin;

public class AmenitiesIndexViewModel
{
    // Active amenities first, then by name
    public List<AmenityListItemViewModel> Items { get; set; } = new();

    // Amenity form in the drawer; null = closed
    public AmenityFormViewModel? Form { get; set; }
}
