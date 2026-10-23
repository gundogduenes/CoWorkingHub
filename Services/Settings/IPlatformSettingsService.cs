using CoWorkingHub.ViewModels.Admin;

namespace CoWorkingHub.Services.Settings;

public interface IPlatformSettingsService
{
    Task<PlatformSettingsViewModel> GetAsync();

    // New rates apply only to new payments; bookings and subscriptions keep the rate they were created with.
    Task<ServiceResult> UpdateAsync(PlatformSettingsViewModel model);
}
