using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.CheckIns;

// The chosen action and the code from the kiosk
public class CheckInSubmitViewModel
{
    public CheckInAction Action { get; set; }

    // Empty when the code is typed by hand
    public Guid? Kiosk { get; set; }

    public string? Code { get; set; }
}
