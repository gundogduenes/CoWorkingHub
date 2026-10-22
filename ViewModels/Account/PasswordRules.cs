namespace CoWorkingHub.ViewModels.Account;

// Password rules in one place: the registration and change password screens use the same rules.
public static class PasswordRules
{
    public const int MinLength = 8;
    public const int MaxLength = 100;

    // At least one uppercase letter and one digit. Turkish uppercase letters count too.
    public const string Pattern = @"^(?=.*[A-ZÇĞİÖŞÜ])(?=.*\d).+$";

    public const string PatternMessage = "Your password must contain at least one uppercase letter and one digit.";
    public const string LengthMessage = "Your password must be between {2} and {1} characters long.";
}
