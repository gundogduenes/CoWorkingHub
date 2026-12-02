using System.Threading.RateLimiting;
using CoWorkingHub.Data;
using CoWorkingHub.Hubs;
using CoWorkingHub.Middleware;
using CoWorkingHub.Models;
using CoWorkingHub.Services.Amenities;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Bookings;
using CoWorkingHub.Services.Catalog;
using CoWorkingHub.Services.CheckIns;
using CoWorkingHub.Services.Companies;
using CoWorkingHub.Services.Email;
using CoWorkingHub.Services.Files;
using CoWorkingHub.Services.Kiosks;
using CoWorkingHub.Services.Locations;
using CoWorkingHub.Services.Maps;
using CoWorkingHub.Services.Notifications;
using CoWorkingHub.Services.Payments;
using CoWorkingHub.Services.Reports;
using CoWorkingHub.Services.Contact;
using CoWorkingHub.Services.Reviews;
using CoWorkingHub.Services.Settings;
using CoWorkingHub.Services.Subscriptions;
using CoWorkingHub.Services.Users;
using CoWorkingHub.Services.VenueApplications;
using CoWorkingHub.Services.Venues;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC and database
builder.Services.AddControllersWithViews();

// Live kiosk screens
builder.Services.AddSignalR();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// Lets services read and write cookies
builder.Services.AddHttpContextAccessor();

// 15-minute session cookie, renewed by RefreshTokenMiddleware
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = AuthDefaults.AccessCookieName;
        options.Cookie.HttpOnly = true;
        // Docker runs on plain HTTP
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Error/403";
        options.ExpireTimeSpan = AuthDefaults.AccessCookieLifetime;
        options.SlidingExpiration = false;

        // Rejects the cookie if the user was deleted or signed out of all devices
        options.Events.OnValidatePrincipal = async context =>
        {
            var authService = context.HttpContext.RequestServices.GetRequiredService<IAuthService>();
            if (context.Principal is null || !await authService.IsPrincipalValidAsync(context.Principal))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            // Roles changed (for example venue staff access was removed): rewrite the cookie, same expiry
            var changed = await authService.GetChangedPrincipalAsync(context.Principal);
            if (changed is not null)
            {
                context.ReplacePrincipal(changed);
                await context.HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, changed, context.Properties);
            }
        };
    });
builder.Services.AddAuthorization();

// At most 10 sign-in, register and email requests per minute per IP
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthDefaults.RateLimitPolicy, context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1)
            }));
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await context.HttpContext.Response.WriteAsync(
            "You have made too many attempts. Please try again in a minute.", cancellationToken);
    };
});

// Email (smtp4dev in development)
builder.Services.Configure<EmailOptions>(builder.Configuration.GetSection("Email"));
builder.Services.AddSingleton<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<ILinkService, LinkService>();

// Google Maps (key and Map ID from User Secrets or .env)
builder.Services.Configure<GoogleMapsOptions>(builder.Configuration.GetSection("GoogleMaps"));

// Application services
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IAccountEmailService, AccountEmailService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IPlatformSettingsService, PlatformSettingsService>();
builder.Services.AddSingleton<ILocationService, LocationService>();
builder.Services.AddScoped<IPhotoStorage, PhotoStorage>();
builder.Services.AddScoped<IVenueApplicationService, VenueApplicationService>();
builder.Services.AddScoped<IVenueApplicationReviewService, VenueApplicationReviewService>();
builder.Services.AddScoped<IVenueAccessService, VenueAccessService>();
builder.Services.AddScoped<IVenueSettingsService, VenueSettingsService>();
builder.Services.AddScoped<IZoneService, ZoneService>();
builder.Services.AddScoped<ISpaceService, SpaceService>();
builder.Services.AddScoped<IStaffService, StaffService>();
builder.Services.AddScoped<IVenueAdminService, VenueAdminService>();
builder.Services.AddScoped<IAmenityService, AmenityService>();
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<ISpaceAvailabilityService, SpaceAvailabilityService>();
builder.Services.AddSingleton<IPaymentProvider, FakePaymentProvider>();
builder.Services.AddScoped<IPaymentMethodService, PaymentMethodService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IBookingService, BookingService>();
builder.Services.AddScoped<ICorporateBookingService, CorporateBookingService>();
builder.Services.AddScoped<IVenueBookingService, VenueBookingService>();
builder.Services.AddScoped<IReviewService, ReviewService>();
builder.Services.AddScoped<IContactService, ContactService>();
builder.Services.AddScoped<IBookingEmailService, BookingEmailService>();
builder.Services.AddScoped<IRevenueService, RevenueService>();
builder.Services.AddScoped<IVenueRevenueService, VenueRevenueService>();
builder.Services.AddScoped<ICompanyService, CompanyService>();
builder.Services.AddScoped<IInvitationService, InvitationService>();
builder.Services.AddScoped<ICompanyAdminService, CompanyAdminService>();
builder.Services.AddScoped<IPackageService, PackageService>();
builder.Services.AddScoped<IDeskAllocationService, DeskAllocationService>();
builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
builder.Services.AddScoped<ISubscriptionRenewalService, SubscriptionRenewalService>();
builder.Services.AddHostedService<BookingReminderWorker>();
builder.Services.AddHostedService<SubscriptionRenewalWorker>();
builder.Services.AddScoped<IKioskService, KioskService>();
builder.Services.AddScoped<IKioskScreenService, KioskScreenService>();
builder.Services.AddScoped<ICheckInService, CheckInService>();
builder.Services.AddHostedService<CheckOutWorker>();

var app = builder.Build();

// Applies pending migrations on startup
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

// Seed data: platform settings, amenities and the admin user
await DbSeeder.SeedAsync(app.Services);

// Sample venues, companies and bookings (Development only)
await SampleDataSeeder.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error/500");
    app.UseHsts();
}

// 404 and other error codes show the error page (the address stays the same)
app.UseStatusCodePagesWithReExecute("/Error/{0}");

app.UseHttpsRedirection();

// Numbers and dates in en-US format ("10.5", not "10,5")
app.UseRequestLocalization("en-US");

// Uploaded photos (wwwroot/uploads). MapStaticAssets only knows the files from build time.
app.UseStaticFiles();

app.UseRouting();

// Order matters: authentication, refresh, then authorization
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<RefreshTokenMiddleware>();
app.UseAuthorization();

app.MapStaticAssets();

// Panels: /Admin, /Venue, /Company
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapHub<KioskHub>("/hubs/kiosk");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
