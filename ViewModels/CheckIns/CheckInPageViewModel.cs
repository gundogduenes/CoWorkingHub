using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.CheckIns;

public class CheckInPageViewModel
{
    public CheckInState State { get; set; } = CheckInState.Outside;

    // Where the user is checked in now
    public string? CurrentVenueName { get; set; }
    public DateTime? CheckedInAt { get; set; }
    public DateTime? BreakStartedAt { get; set; }
    public int TotalBreakMinutes { get; set; }
    public string? Source { get; set; }
}
