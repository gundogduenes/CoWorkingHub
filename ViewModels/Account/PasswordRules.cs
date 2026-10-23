namespace CoWorkingHub.ViewModels.Account;

// Shared by register and change password
public static class PasswordRules
{
    public const int MinLength = 8;
    public const int MaxLength = 100;

    // At least one uppercase letter and one digit (Turkish letters too)
    public const string Pattern = @"^(?=.*[A-ZÇĞİÖŞÜ])(?=.*\d).+$";

    public const string PatternMessage = "Your password must contain at least one uppercase letter and one digit.";
    public const string LengthMessage = "Your password must be between {2} and {1} characters long.";
}
