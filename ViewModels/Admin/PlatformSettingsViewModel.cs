using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.Admin;

// Commission rates as percentages: 10 = 10%.
public class PlatformSettingsViewModel
{
    [Range(0, 100, ErrorMessage = "Booking commission must be between {1} and {2}.")]
    [Display(Name = "Booking commission (%)")]
    public decimal BookingCommissionRate { get; set; }

    [Range(0, 100, ErrorMessage = "Subscription commission must be between {1} and {2}.")]
    [Display(Name = "Subscription commission (%)")]
    public decimal SubscriptionCommissionRate { get; set; }
}
