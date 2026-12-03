namespace CoWorkingHub.ViewModels.VenuePanel;

public class VenueSubscribersViewModel
{
    // "current" or "past"
    public string Tab { get; set; } = "current";
    public string? Query { get; set; }
    public int CurrentCount { get; set; }
    public int PastCount { get; set; }
    public bool IsManager { get; set; }
    public List<VenueSubscriptionItemViewModel> Items { get; set; } = new();
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
