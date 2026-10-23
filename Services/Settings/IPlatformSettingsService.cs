using CoWorkingHub.ViewModels.Admin;

namespace CoWorkingHub.Services.Settings;

public interface IPlatformSettingsService
{
    Task<PlatformSettingsViewModel> GetAsync();

    // New rates apply only to new bookings and subscriptions.
    Task<ServiceResult> UpdateAsync(PlatformSettingsViewModel model);
}
