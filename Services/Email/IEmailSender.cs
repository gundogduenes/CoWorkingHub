namespace CoWorkingHub.Services.Email;

public interface IEmailSender
{
    // Errors are logged, not thrown
    Task SendAsync(string toEmail, string subject, string htmlBody);
}
