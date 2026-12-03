namespace CoWorkingHub.ViewModels.CompanyPanel;

public class CompanyMembersViewModel
{
    public List<CompanyMemberViewModel> Items { get; set; } = new();
    public int AdminCount { get; set; }
    public int EmployeeCount { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
