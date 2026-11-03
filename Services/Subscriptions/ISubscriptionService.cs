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

    // Null if the subscription can't be changed
    Task<ChangePackageViewModel?> GetChangeOptionsAsync(Guid companyId, Guid subscriptionId);

    Task<ChangeConfirmViewModel?> GetChangeConfirmAsync(Guid companyId, Guid subscriptionId, Guid packageId);

    // Upgrade starts now, downgrade is scheduled after the current one
    Task<ServiceResult> ChangePackageAsync(Guid userId, Guid companyId, ChangeConfirmViewModel model);

    Task<ServiceResult> CancelScheduledAsync(Guid companyId, Guid subscriptionId);

    Task<VenueSubscribersViewModel> GetVenueSubscribersAsync(Guid venueId, string? tab, bool isManager);
}
