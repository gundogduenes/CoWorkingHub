namespace CoWorkingHub.Services.Email;

// Full links (with the host) for emails
public interface ILinkService
{
    string Action(string action, string controller, object? values = null);
}
