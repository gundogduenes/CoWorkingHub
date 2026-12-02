using CoWorkingHub.Models;
using CoWorkingHub.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Data;

// Adds the platform settings, the amenities and the admin user if they are missing.
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();
        var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger(nameof(DbSeeder));

        if (!await db.PlatformSettings.AnyAsync())
        {
            // Rates are stored as percentages: 10 = 10%.
            db.PlatformSettings.Add(new PlatformSetting
            {
                BookingCommissionRate = configuration.GetValue("Seed:BookingCommissionRate", 10m),
                SubscriptionCommissionRate = configuration.GetValue("Seed:SubscriptionCommissionRate", 8m)
            });
            logger.LogInformation("Platform settings created.");
        }

        if (!await db.Amenities.AnyAsync())
        {
            // Amenities venues can choose; the admin can add more on the Amenities page.
            db.Amenities.AddRange(
                new Amenity { Name = "Wi-Fi", Icon = "bi-wifi" },
                new Amenity { Name = "Coffee & Tea", Icon = "bi-cup-hot" },
                new Amenity { Name = "Kitchen", Icon = "bi-egg-fried" },
                new Amenity { Name = "Snacks & Drinks", Icon = "bi-cup-straw" },
                new Amenity { Name = "Printer", Icon = "bi-printer" },
                new Amenity { Name = "Monitors", Icon = "bi-display" },
                new Amenity { Name = "Projector", Icon = "bi-projector" },
                new Amenity { Name = "Whiteboard", Icon = "bi-easel" },
                new Amenity { Name = "Video Conferencing", Icon = "bi-camera-video" },
                new Amenity { Name = "Phone Booths", Icon = "bi-telephone" },
                new Amenity { Name = "Power Outlets", Icon = "bi-plug" },
                new Amenity { Name = "Air Conditioning", Icon = "bi-snow" },
                new Amenity { Name = "Heating", Icon = "bi-thermometer-sun" },
                new Amenity { Name = "Parking", Icon = "bi-p-square" },
                new Amenity { Name = "Bike Parking", Icon = "bi-bicycle" },
                new Amenity { Name = "EV Charging", Icon = "bi-ev-station" },
                new Amenity { Name = "Lockers", Icon = "bi-lock" },
                new Amenity { Name = "24/7 Access", Icon = "bi-clock" },
                new Amenity { Name = "Accessible", Icon = "bi-universal-access" },
                new Amenity { Name = "Reception", Icon = "bi-person-badge" },
                new Amenity { Name = "Security", Icon = "bi-shield-check" },
                new Amenity { Name = "Mail Handling", Icon = "bi-mailbox" },
                new Amenity { Name = "Event Space", Icon = "bi-people" },
                new Amenity { Name = "Outdoor Terrace", Icon = "bi-sun" },
                new Amenity { Name = "Game Room", Icon = "bi-controller" });
            logger.LogInformation("Amenities created.");
        }

        // The admin password comes from User Secrets (local) or .env (Docker), never from a file.
        // Without a password the admin is not created.
        var adminEmail = configuration["Seed:Admin:Email"];
        var adminPassword = configuration["Seed:Admin:Password"];

        if (!string.IsNullOrWhiteSpace(adminEmail) && !string.IsNullOrWhiteSpace(adminPassword))
        {
            var email = EmailNormalizer.Normalize(adminEmail);

            if (!await db.Users.AnyAsync(u => u.Email == email))
            {
                var admin = new User
                {
                    FirstName = configuration["Seed:Admin:FirstName"] ?? "System",
                    LastName = configuration["Seed:Admin:LastName"] ?? "Administrator",
                    Email = email,
                    IsSystemAdmin = true,
                    EmailConfirmedAt = DateTime.UtcNow
                };
                admin.PasswordHash = passwordHasher.HashPassword(admin, adminPassword);

                db.Users.Add(admin);
                logger.LogInformation("System administrator created: {Email}", email);
            }
        }

        await db.SaveChangesAsync();
    }
}
