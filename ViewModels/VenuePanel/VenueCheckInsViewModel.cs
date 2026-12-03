namespace CoWorkingHub.ViewModels.VenuePanel;

public class VenueCheckInsViewModel
{
    public DateOnly Date { get; set; }
    public DateOnly? PreviousDate { get; set; }
    public DateOnly? NextDate { get; set; }
    public int InsideCount { get; set; }
    public int OnBreakCount { get; set; }

    // Open check-ins; only filled for today
    public List<CheckInItemViewModel> Inside { get; set; } = new();

    public List<CheckInItemViewModel> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
