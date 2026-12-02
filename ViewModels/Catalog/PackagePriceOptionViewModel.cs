namespace CoWorkingHub.ViewModels.Catalog;

public class PackagePriceOptionViewModel
{
    public Guid Id { get; set; }
    public int Months { get; set; }
    public decimal Price { get; set; }
    public decimal MonthlyPrice { get; set; }

    // Price without the discount, null when there is no discount
    public decimal? OriginalPrice { get; set; }
    public int DiscountPercent { get; set; }
}
