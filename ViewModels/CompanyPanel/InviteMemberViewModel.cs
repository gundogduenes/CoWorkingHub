using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.CompanyPanel;

public class InviteMemberViewModel
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [StringLength(200)]
    public string Email { get; set; } = string.Empty;

    // Empty = no limit
    [Range(0, 1000000, ErrorMessage = "The limit must be 0 or more.")]
    [Display(Name = "Monthly spending limit")]
    public decimal? MonthlySpendingLimit { get; set; }
}
