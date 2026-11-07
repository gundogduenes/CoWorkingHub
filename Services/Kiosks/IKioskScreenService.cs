using CoWorkingHub.Models;
using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.Services.Kiosks;

// Shows a scan result on the kiosk screen
public interface IKioskScreenService
{
    // Also renews the kiosk's code, successful or not
    Task ShowScanAsync(KioskDevice kiosk, Guid userId, CheckInAction action, ServiceResult result);
}
