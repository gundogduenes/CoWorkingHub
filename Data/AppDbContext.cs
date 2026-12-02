using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Users and sessions
    public DbSet<User> Users => Set<User>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<UserToken> UserTokens => Set<UserToken>();

    // Venues
    public DbSet<VenueApplication> VenueApplications => Set<VenueApplication>();
    public DbSet<Venue> Venues => Set<Venue>();
    public DbSet<Amenity> Amenities => Set<Amenity>();
    public DbSet<WorkingHour> WorkingHours => Set<WorkingHour>();
    public DbSet<Zone> Zones => Set<Zone>();
    public DbSet<Space> Spaces => Set<Space>();
    public DbSet<VenueStaff> VenueStaff => Set<VenueStaff>();
    public DbSet<KioskDevice> KioskDevices => Set<KioskDevice>();
    public DbSet<StaffInvitation> StaffInvitations => Set<StaffInvitation>();

    // Companies
    public DbSet<Company> Companies => Set<Company>();
    public DbSet<CompanyMembership> CompanyMemberships => Set<CompanyMembership>();
    public DbSet<Invitation> Invitations => Set<Invitation>();

    // Packages and subscriptions
    public DbSet<Package> Packages => Set<Package>();
    public DbSet<PackagePrice> PackagePrices => Set<PackagePrice>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<DeskAllocation> DeskAllocations => Set<DeskAllocation>();

    // Bookings and check-ins
    public DbSet<Booking> Bookings => Set<Booking>();
    public DbSet<CheckIn> CheckIns => Set<CheckIn>();
    public DbSet<BookingActivity> BookingActivities => Set<BookingActivity>();

    // Reviews
    public DbSet<VenueReview> VenueReviews => Set<VenueReview>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();

    // Payments
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<PlatformSetting> PlatformSettings => Set<PlatformSetting>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Applies the classes in Data/Configurations
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        // No cascade delete
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
        {
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // All money and rate fields are numeric(18,2)
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);
    }
}
