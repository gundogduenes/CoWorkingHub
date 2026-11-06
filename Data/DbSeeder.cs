using CoWorkingHub.Models;
using CoWorkingHub.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CoWorkingHub.Data;

// Adds the platform settings and the admin user if they are missing.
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
