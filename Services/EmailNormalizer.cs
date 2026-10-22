namespace CoWorkingHub.Services;

// Emails are always saved to the database in the same format: "Ayse@Mail.com " -> "ayse@mail.com".
// Registration, sign-in and invitations use this method so the same address never looks like two different accounts.
public static class EmailNormalizer
{
    public static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
