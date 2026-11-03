namespace CoWorkingHub.ViewModels.CompanyPanel;

public class ChangePackageViewModel
{
    public Guid SubscriptionId { get; set; }
    public string VenueName { get; set; } = string.Empty;
    public string CurrentPackageName { get; set; } = string.Empty;
    public string CurrentColor { get; set; } = string.Empty;
    public DateOnly CurrentEndDate { get; set; }
    public List<ChangeOptionViewModel> Options { get; set; } = new();
}
