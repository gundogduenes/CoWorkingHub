namespace CoWorkingHub.ViewModels.Bookings;

public class CardOptionViewModel
{
    public Guid Id { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Last4 { get; set; } = string.Empty;
    public int ExpMonth { get; set; }
    public int ExpYear { get; set; }
    public bool IsDefault { get; set; }
}
