namespace CoWorkingHub.ViewModels.Admin;

public class AdminCompanyIndexViewModel
{
    // "active", "closed" or null = all
    public string? Status { get; set; }
    public string? Query { get; set; }
    public int ActiveCount { get; set; }
    public int ClosedCount { get; set; }
    public List<AdminCompanyListItemViewModel> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
