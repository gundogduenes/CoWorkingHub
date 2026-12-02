namespace CoWorkingHub.ViewModels.Account;

// What ends when the account is deleted, shown in the delete dialog
public class AccountDeleteSummaryViewModel
{
    public int UpcomingBookingCount { get; set; }
    public decimal RefundTotal { get; set; }

    // Membership as a normal member
    public string? CompanyName { get; set; }

    // Staff roles that are not manager
    public List<string> StaffVenueNames { get; set; } = new();

    // A manager can't delete the account
    public string? ManagedCompanyName { get; set; }
    public string? ManagedVenueName { get; set; }
}
