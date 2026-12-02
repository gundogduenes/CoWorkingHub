namespace CoWorkingHub.ViewModels.Contact;

public class AdminContactIndexViewModel
{
    // true: only unread messages (the default tab)
    public bool UnreadOnly { get; set; }
    public string? Query { get; set; }
    public int UnreadCount { get; set; }
    public int TotalCount { get; set; }
    public List<ContactMessageItemViewModel> Items { get; set; } = [];
    public int Page { get; set; }
    public int TotalPages { get; set; }
}
