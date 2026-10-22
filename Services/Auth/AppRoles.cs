namespace CoWorkingHub.Services.Auth;

// These roles are only used to show panel links in the menu and to protect the Admin area.
// Venue and company permissions are checked in the service against the database on every request.
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string VenueStaff = "VenueStaff";
    public const string CompanyMember = "CompanyMember";
}
