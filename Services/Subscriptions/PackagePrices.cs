using CoWorkingHub.Models;
using CoWorkingHub.ViewModels.Catalog;

namespace CoWorkingHub.Services.Subscriptions;

// Month options of a package with their discount
public static class PackagePrices
{
    // The discount is compared with the monthly price of the shortest option
    public static List<PackagePriceOptionViewModel> ToOptions(List<PackagePrice> prices)
    {
        var sorted = prices.OrderBy(p => p.Months).ToList();
        if (sorted.Count == 0)
        {
            return new List<PackagePriceOptionViewModel>();
        }

        var baseMonthly = sorted[0].Price / sorted[0].Months;
        var options = new List<PackagePriceOptionViewModel>();
        foreach (var price in sorted)
        {
            var fullPrice = Math.Round(baseMonthly * price.Months, 2);
            var discount = (int)Math.Round((fullPrice - price.Price) / fullPrice * 100);
            options.Add(new PackagePriceOptionViewModel
            {
                Id = price.Id,
                Months = price.Months,
                Price = price.Price,
                MonthlyPrice = Math.Round(price.Price / price.Months, 2),
                OriginalPrice = discount > 0 ? fullPrice : null,
                DiscountPercent = discount > 0 ? discount : 0
            });
        }

        return options;
    }
}
