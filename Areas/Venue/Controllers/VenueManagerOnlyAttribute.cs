namespace CoWorkingHub.Areas.Venue.Controllers;

// Pages that only the venue manager can open (checked in VenuePanelController)
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class VenueManagerOnlyAttribute : Attribute;
