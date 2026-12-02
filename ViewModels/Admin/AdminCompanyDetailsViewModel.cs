using CoWorkingHub.ViewModels.CompanyPanel;

namespace CoWorkingHub.ViewModels.Admin;

public class AdminCompanyDetailsViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? TaxNumber { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
    public int PendingInvitationCount { get; set; }
    public int ActivePackageCount { get; set; }
    public int BookingCount { get; set; }
    public decimal MonthSpending { get; set; }
    public decimal MonthCommission { get; set; }
    public decimal TotalSpending { get; set; }
    public decimal TotalCommission { get; set; }
    public List<CompanyMemberViewModel> Members { get; set; } = new();
    public List<AdminCompanyPackageItemViewModel> Packages { get; set; } = new();
}
