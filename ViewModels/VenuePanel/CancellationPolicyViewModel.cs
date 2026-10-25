using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class CancellationPolicyViewModel
{
    [Range(0, 168, ErrorMessage = "Free cancellation must be between {1} and {2} hours.")]
    [Display(Name = "Free cancellation (hours before the start)")]
    public int FreeCancellationHours { get; set; }

    [Range(0, 100, ErrorMessage = "The refund must be between {1} and {2} percent.")]
    [Display(Name = "Refund for a late cancellation (%)")]
    public int LateCancellationRefundPercent { get; set; }
}
