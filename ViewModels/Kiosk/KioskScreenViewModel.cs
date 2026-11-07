namespace CoWorkingHub.ViewModels.Kiosk;

public class KioskScreenViewModel
{
    public string VenueName { get; set; } = string.Empty;
    public string KioskName { get; set; } = string.Empty;
    public string District { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string QrSvg { get; set; } = string.Empty;
    public string ManualCode { get; set; } = string.Empty;
    public int SecondsLeft { get; set; }
    public int InsideCount { get; set; }
}
