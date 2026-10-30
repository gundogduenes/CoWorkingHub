using CoWorkingHub.ViewModels.CompanyPanel;
using CoWorkingHub.ViewModels.VenuePanel;

namespace CoWorkingHub.Services.Subscriptions;

// Company subscriptions to venue packages
public interface ISubscriptionService
{
    Task<CompanySubscriptionsViewModel> GetCompanyListAsync(Guid companyId);

    // Null if the package can't be bought
    Task<SubscribeViewModel?> GetSubscribeFormAsync(Guid companyId, Guid packageId);

    Task<ServiceResult> SubscribeAsync(Guid userId, Guid companyId, SubscribeViewModel model);

    Task<ServiceResult> SetAutoRenewAsync(Guid companyId, Guid subscriptionId, bool enabled);

    Task<VenueSubscribersViewModel> GetVenueSubscribersAsync(Guid venueId, string? tab, bool isManager);
}
