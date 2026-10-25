namespace CoWorkingHub.Services;

// "Ayse@Mail.com " -> "ayse@mail.com", so one address never becomes two accounts.
public static class EmailNormalizer
{
    public static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
