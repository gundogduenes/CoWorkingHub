using System.ComponentModel.DataAnnotations;

namespace CoWorkingHub.ViewModels.CompanyPanel;

public class SpendingLimitViewModel
{
    public Guid Id { get; set; }

    // Empty = no limit
    [Range(0, 1000000, ErrorMessage = "The limit must be 0 or more.")]
    public decimal? MonthlySpendingLimit { get; set; }
}
