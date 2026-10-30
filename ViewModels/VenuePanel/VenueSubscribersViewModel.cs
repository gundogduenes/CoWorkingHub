namespace CoWorkingHub.ViewModels.VenuePanel;

public class VenueSubscribersViewModel
{
    // "current" or "past"
    public string Tab { get; set; } = "current";
    public int CurrentCount { get; set; }
    public int PastCount { get; set; }
    public bool IsManager { get; set; }
    public List<VenueSubscriptionItemViewModel> Items { get; set; } = new();
}
