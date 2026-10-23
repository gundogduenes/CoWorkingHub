using System.Threading.RateLimiting;
using CoWorkingHub.Data;
using CoWorkingHub.Middleware;
using CoWorkingHub.Models;
using CoWorkingHub.Services.Auth;
using CoWorkingHub.Services.Settings;
using CoWorkingHub.Services.Users;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC and database
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

// So services can access the current request (to read/write cookies)
builder.Services.AddHttpContextAccessor();

// Session: a 15-minute cookie. RefreshTokenMiddleware renews it when it expires.
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = AuthDefaults.AccessCookieName;
        options.Cookie.HttpOnly = true;
        // Secure on HTTPS; the Docker container runs on plain HTTP, so the cookie must work there too
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.ExpireTimeSpan = AuthDefaults.AccessCookieLifetime;
        options.SlidingExpiration = false;

        // On every request: has the user been deleted, or has there been a "sign out of all devices" or a password change?
        options.Events.OnValidatePrincipal = async context =>
        {
            var authService = context.HttpContext.RequestServices.GetRequiredService<IAuthService>();
            if (context.Principal is null || !await authService.IsPrincipalValidAsync(context.Principal))
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            }
        };
    });
builder.Services.AddAuthorization();

// Sign-in and registration: at most 10 attempts per minute from the same IP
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

// Application services
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IPlatformSettingsService, PlatformSettingsService>();

var app = builder.Build();

// Applies pending migrations on startup, so a fresh database (for example in Docker) gets its tables automatically
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

// Initial data: platform settings and the system administrator (added if missing)
await DbSeeder.SeedAsync(app.Services);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// The site is in English: numbers and dates are read and shown in en-US format ("10.5", not "10,5"),
// whatever the language of the computer the app runs on.
app.UseRequestLocalization("en-US");

app.UseRouting();

// Order matters: first identify the user (Authentication), then refresh if needed, and authorization (Authorization) last
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<RefreshTokenMiddleware>();
app.UseAuthorization();

app.MapStaticAssets();

// Panels: /Admin
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
