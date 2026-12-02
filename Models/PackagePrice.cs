namespace CoWorkingHub.Models;

// One month option of a package with its own price
public class PackagePrice
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid PackageId { get; set; }
    public Package Package { get; set; } = default!;
    public int Months { get; set; }

    // Total price for all the months
    public decimal Price { get; set; }
}
