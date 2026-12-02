using CoWorkingHub.ViewModels.Catalog;

namespace CoWorkingHub.ViewModels.CompanyPanel;

public class ChangeOptionViewModel
{
    public CatalogPackageViewModel Package { get; set; } = new();

    // Month options the company can change to
    public List<ChangeMonthOptionViewModel> Months { get; set; } = new();
}
