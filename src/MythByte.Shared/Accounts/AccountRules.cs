using System.Text.RegularExpressions;
using MythByte.Shared.Validation;

namespace MythByte.Shared.Accounts;

public static partial class AccountRules
{
    public static string? UsernameProblem(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return "Username is required.";
        if (username.Length < FieldLimits.UsernameMinLength || username.Length > FieldLimits.UsernameMaxLength)
            return $"Username must be {FieldLimits.UsernameMinLength} to {FieldLimits.UsernameMaxLength} characters.";
        if (!UsernamePattern().IsMatch(username))
            return "Username may only contain letters, digits and underscores.";

        return null;
    }

    public static string? EmailProblem(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return "Email is required.";
        if (email.Length > FieldLimits.EmailMaxLength)
            return $"Email can be at most {FieldLimits.EmailMaxLength} characters.";
        if (!EmailPattern().IsMatch(email))
            return "Email is not a valid email address.";

        return null;
    }

    public static string? PasswordProblem(string password)
    {
        if (string.IsNullOrEmpty(password))
            return "Password is required.";
        if (password.Length < FieldLimits.PasswordMinLength || password.Length > FieldLimits.PasswordMaxLength)
            return $"Password must be {FieldLimits.PasswordMinLength} to {FieldLimits.PasswordMaxLength} characters.";
        if (!password.Any(char.IsLower) || !password.Any(char.IsUpper) || !password.Any(char.IsDigit))
            return "Password needs an upper case letter, a lower case letter and a digit.";

        return null;
    }

    [GeneratedRegex("^[A-Za-z0-9_]+$")]
    private static partial Regex UsernamePattern();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();
}
