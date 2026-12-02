using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class PackagePriceRowViewModel
{
    [Range(1, 12, ErrorMessage = "Duration must be between {1} and {2} months.")]
    [Display(Name = "Months")]
    public int Months { get; set; } = 1;

    // Total price for all the months
    [Range(typeof(decimal), "0.01", "10000000", ErrorMessage = "Price must be between {1} and {2}.")]
    [Display(Name = "Price")]
    public decimal Price { get; set; }
}
