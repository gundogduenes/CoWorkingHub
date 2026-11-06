namespace CoWorkingHub.ViewModels.VenuePanel;

public class CheckInItemViewModel
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Source { get; set; } = string.Empty;
    public DateTime CheckedInAt { get; set; }
    public DateTime? CheckedOutAt { get; set; }
    public DateTime? BreakStartedAt { get; set; }
    public int TotalBreakMinutes { get; set; }
    public bool AutoCheckedOut { get; set; }
    public bool IsInside { get; set; }
    public bool IsOnBreak { get; set; }
}
