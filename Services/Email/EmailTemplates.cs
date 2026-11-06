using System.Net;

namespace CoWorkingHub.Services.Email;

// HTML bodies of the emails
public static class EmailTemplates
{
    public static string ConfirmEmail(string firstName, string link)
    {
        return Layout(
            $"Hi {Encode(firstName)},",
            "Please verify your email address to sign in to CoWorkingHub. The link is valid for 24 hours.",
            "Verify email",
            link);
    }

    public static string ResetPassword(string firstName, string link)
    {
        return Layout(
            $"Hi {Encode(firstName)},",
            "We received a request to reset your password. The link is valid for 1 hour. If you didn't ask for this, you can ignore this email.",
            "Reset password",
            link);
    }

    public static string StaffInvitation(string venueName, string invitedByName, string link, bool hasAccount)
    {
        var text = $"{Encode(invitedByName)} invited you to join the staff of <strong>{Encode(venueName)}</strong>. The invitation is valid for 7 days.";
        if (!hasAccount)
        {
            text += " Create an account with this email address, verify it, then accept the invitation on My Invitations.";
        }

        return Layout("Hello,", text, hasAccount ? "See invitation" : "Create account", link);
    }

    public static string CompanyInvitation(string companyName, string invitedByName, string link)
    {
        return Layout(
            "Hello,",
            $"{Encode(invitedByName)} invited you to join <strong>{Encode(companyName)}</strong> on CoWorkingHub. The invitation is valid for 7 days.",
            "See invitation",
            link);
    }

    private static string Layout(string greeting, string text, string buttonText, string link)
    {
        var url = Encode(link);
        return $"""
            <div style="font-family: Arial, sans-serif; max-width: 520px; margin: 0 auto; padding: 24px; color: #1f2937;">
                <p style="font-size: 20px; font-weight: bold; margin: 0 0 24px;">CoWorkingHub</p>
                <p>{greeting}</p>
                <p>{text}</p>
                <p style="margin: 28px 0;">
                    <a href="{url}" style="background: #d95f00; color: #ffffff; padding: 12px 22px; border-radius: 8px; text-decoration: none; display: inline-block;">{buttonText}</a>
                </p>
                <p style="font-size: 13px; color: #6b7280;">If the button doesn't work, open this link:<br>{url}</p>
            </div>
            """;
    }

    private static string Encode(string value) => WebUtility.HtmlEncode(value);
}
