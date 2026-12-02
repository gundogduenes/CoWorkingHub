namespace CoWorkingHub.ViewModels.CompanyPanel;

// A member who is at a venue right now
public class CompanyCheckedInViewModel
{
    public string MemberName { get; set; } = string.Empty;
    public string VenueName { get; set; } = string.Empty;
    public DateTime CheckedInAt { get; set; }
    public bool OnBreak { get; set; }
}
