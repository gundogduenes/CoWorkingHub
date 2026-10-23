using CoWorkingHub.Data;
using CoWorkingHub.ViewModels.Admin;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Services.Settings;

// PlatformSettings has a single row, created by DbSeeder on startup.
public class PlatformSettingsService(AppDbContext db) : IPlatformSettingsService
{
    public async Task<PlatformSettingsViewModel> GetAsync()
    {
        var settings = await db.PlatformSettings.SingleAsync();

        return new PlatformSettingsViewModel
        {
            BookingCommissionRate = settings.BookingCommissionRate,
            SubscriptionCommissionRate = settings.SubscriptionCommissionRate
        };
    }

    public async Task<ServiceResult> UpdateAsync(PlatformSettingsViewModel model)
    {
        var settings = await db.PlatformSettings.SingleAsync();

        // The database column keeps 2 decimal places.
        settings.BookingCommissionRate = Math.Round(model.BookingCommissionRate, 2);
        settings.SubscriptionCommissionRate = Math.Round(model.SubscriptionCommissionRate, 2);
        await db.SaveChangesAsync();

        return ServiceResult.Success();
    }
}
