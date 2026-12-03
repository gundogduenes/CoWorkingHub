using CoWorkingHub.ViewModels.Admin;

namespace CoWorkingHub.Services.Reports;

// Platform revenue for the admin panel
public interface IRevenueService
{
    // Dates are Türkiye days, both inclusive
    Task<AdminRevenueViewModel> GetRevenueAsync(DateOnly from, DateOnly to, int page);

    Task<AdminDashboardViewModel> GetDashboardAsync();
}
