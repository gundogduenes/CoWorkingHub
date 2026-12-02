namespace CoWorkingHub.ViewModels.VenuePanel;

public class VenueRevenueViewModel
{
    // month, last-month, 3-months or year
    public string Period { get; set; } = "month";

    // Paid amounts before refunds
    public decimal Gross { get; set; }
    public decimal Commission { get; set; }

    // Gross - Refunds - Commission
    public decimal Net { get; set; }
    public decimal Refunds { get; set; }
    public int RefundCount { get; set; }

    // Gross compared with the previous period of the same length, null if that was 0
    public int? ChangePercent { get; set; }
    public string PreviousLabel { get; set; } = string.Empty;

    // Days for one month, months for longer periods; refunds are taken off
    public List<string> ChartLabels { get; set; } = new();
    public List<decimal> ChartBookings { get; set; } = new();
    public List<decimal> ChartPackages { get; set; } = new();
    public List<decimal> ChartBookingsNet { get; set; } = new();
    public List<decimal> ChartPackagesNet { get; set; } = new();

    // Gross by source
    public decimal IndividualBookings { get; set; }
    public decimal CompanyBookings { get; set; }
    public decimal CompanyPackages { get; set; }

    // Gross bookings by space type
    public decimal DeskRevenue { get; set; }
    public decimal MeetingRoomRevenue { get; set; }
    public decimal PrivateOfficeRevenue { get; set; }

    public List<VenueRevenueSpaceViewModel> TopSpaces { get; set; } = new();

    public List<VenueRevenuePaymentViewModel> Payments { get; set; } = new();
    public int PaymentCount { get; set; }
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
}
