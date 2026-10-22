using CoWorkingHub.Models;
using CoWorkingHub.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Data;

// Adds the initial data on startup if it is missing: platform settings (a single row) and the system administrator.
// Safe to run repeatedly; it does not touch existing records.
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

        // Admin details come from configuration (appsettings.json "Seed" section).
        // The password is never kept in a file: locally it comes from User Secrets, in Docker from ADMIN_PASSWORD in .env.
        // If no password is set, the admin is not created.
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
                    IsSystemAdmin = true
                };
                admin.PasswordHash = passwordHasher.HashPassword(admin, adminPassword);

                db.Users.Add(admin);
                logger.LogInformation("System administrator created: {Email}", email);
            }
        }

        await db.SaveChangesAsync();
    }
}
