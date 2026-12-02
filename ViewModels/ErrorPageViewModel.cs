namespace CoWorkingHub.ViewModels;

public class ErrorPageViewModel
{
    public int StatusCode { get; set; }
    // Shown on 500 pages so a problem can be found in the logs
    public string? RequestId { get; set; }
}
