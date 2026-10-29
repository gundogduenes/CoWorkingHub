using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.VenuePanel;

// Cancel by the venue; the list filters are posted back to return to the same page
public class CancelBookingViewModel
{
    public Guid Id { get; set; }

    [Required(ErrorMessage = "Please write a reason.")]
    [StringLength(500, ErrorMessage = "The reason can be at most {1} characters long.")]
    public string Reason { get; set; } = string.Empty;

    public string? Tab { get; set; }
    public DateOnly? Date { get; set; }
    public Guid? SpaceId { get; set; }
    public int Page { get; set; } = 1;
}
