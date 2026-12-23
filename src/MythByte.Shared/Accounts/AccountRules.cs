using System.Text.RegularExpressions;
using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.Shared.Accounts;

public static partial class AccountRules
{
    public static TextMessage? UsernameProblem(string username)
    {
        if (string.IsNullOrWhiteSpace(username))
            return AccountMessages.UsernameRequired;
        if (username.Length < FieldLimits.UsernameMinLength || username.Length > FieldLimits.UsernameMaxLength)
            return AccountMessages.UsernameLength;
        if (!UsernamePattern().IsMatch(username))
            return AccountMessages.UsernameCharacters;

        return null;
    }

    public static TextMessage? EmailProblem(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return AccountMessages.EmailRequired;
        if (email.Length > FieldLimits.EmailMaxLength)
            return AccountMessages.EmailLength;
        if (!EmailPattern().IsMatch(email))
            return AccountMessages.EmailInvalid;

        return null;
    }

    public static TextMessage? PasswordProblem(string password)
    {
        if (string.IsNullOrEmpty(password))
            return AccountMessages.PasswordRequired;
        if (password.Length < FieldLimits.PasswordMinLength || password.Length > FieldLimits.PasswordMaxLength)
            return AccountMessages.PasswordLength;
        if (!password.Any(char.IsLower) || !password.Any(char.IsUpper) || !password.Any(char.IsDigit))
            return AccountMessages.PasswordWeak;

        return null;
    }

    [GeneratedRegex("^[A-Za-z0-9_]+$")]
    private static partial Regex UsernamePattern();

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailPattern();
}
