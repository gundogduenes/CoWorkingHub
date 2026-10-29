using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.VenuePanel;

// Moves a booking to another space; the list filters are posted back to return to the same page
public class TransferBookingViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Please choose a space.")]
    public Guid? TargetSpaceId { get; set; }

    public string? Tab { get; set; }
    public DateOnly? Date { get; set; }
    public Guid? SpaceId { get; set; }
    public int Page { get; set; } = 1;
}
