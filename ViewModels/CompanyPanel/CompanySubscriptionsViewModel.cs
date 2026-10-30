namespace CoWorkingHub.ViewModels.CompanyPanel;

public class CompanySubscriptionsViewModel
{
    public List<CompanySubscriptionItemViewModel> Current { get; set; } = new();
    public List<CompanySubscriptionItemViewModel> Past { get; set; } = new();
}
