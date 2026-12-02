namespace CoWorkingHub.Services.Email;

// "Email" section of appsettings; the password comes from User Secrets or .env
public class EmailOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 2525;
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string FromEmail { get; set; } = "no-reply@coworkinghub.com";
    public string FromName { get; set; } = "CoWorkingHub";
    // Contact page messages go here
    public string ContactToEmail { get; set; } = "info@coworkinghub.com";
}
