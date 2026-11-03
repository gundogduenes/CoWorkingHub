using CoWorkingHub.ViewModels.Catalog;

namespace CoWorkingHub.ViewModels.CompanyPanel;

public class ChangeOptionViewModel
{
    public CatalogPackageViewModel Package { get; set; } = new();
    public bool IsUpgrade { get; set; }
    public decimal AmountDue { get; set; }
    public DateOnly StartDate { get; set; }
}
