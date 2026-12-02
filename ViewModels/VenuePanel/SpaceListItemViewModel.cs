using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.VenuePanel;

public class SpaceListItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public SpaceType Type { get; set; }
    public int Capacity { get; set; }
    public decimal HourlyPrice { get; set; }
    public decimal? MonthlyPrice { get; set; }
    public CustomerAccess Access { get; set; }
    public SpaceStatus Status { get; set; }
    public string? StatusNote { get; set; }
    public string? CoverPhotoUrl { get; set; }
    public int MinBookingHours { get; set; }
    public int? MaxBookingHours { get; set; }
    public int UpcomingBookingCount { get; set; }
}
