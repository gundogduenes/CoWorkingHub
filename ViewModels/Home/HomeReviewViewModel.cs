using CoWorkingHub.Models.Enums;

namespace CoWorkingHub.ViewModels.Home;

public class HomeReviewViewModel
{
    public int Rating { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Comment { get; set; } = string.Empty;
    public SpaceType SpaceType { get; set; }
    public string VenueName { get; set; } = string.Empty;
}
