namespace CoWorkingHub.ViewModels.CompanyPanel;

public class ChangeMonthOptionViewModel
{
    public int Months { get; set; }
    public decimal Price { get; set; }
    public decimal MonthlyPrice { get; set; }
    public decimal? OriginalPrice { get; set; }
    public int DiscountPercent { get; set; }
    public bool IsUpgrade { get; set; }
    public decimal AmountDue { get; set; }
    public DateOnly StartDate { get; set; }
}
