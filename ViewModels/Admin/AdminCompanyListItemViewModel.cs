namespace CoWorkingHub.ViewModels.Admin;

public class AdminCompanyListItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? TaxNumber { get; set; }
    public int MemberCount { get; set; }
    public List<string> AdminNames { get; set; } = new();
    public DateTime CreatedAt { get; set; }
    public DateTime? ClosedAt { get; set; }
}
