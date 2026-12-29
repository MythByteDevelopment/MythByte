using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.Shared.Accounts;

public static class AccountMessages
{
    public static readonly TextMessage InvalidCredentials = new("account.invalid_credentials");
    public static readonly TextMessage NotFound = new("account.not_found");
    public static readonly TextMessage LoginRequired = new("account.login_required");
    public static readonly TextMessage LoginLength = TextMessage.With("account.login_length", ("max", FieldLimits.EmailMaxLength));
    public static readonly TextMessage LoginLocked = new("account.login_locked");
    public static readonly TextMessage UsernameTaken = new("account.username_taken");
    public static readonly TextMessage UsernameRequired = new("account.username_required");
    public static readonly TextMessage UsernameLength = TextMessage.With("account.username_length", ("min", FieldLimits.UsernameMinLength), ("max", FieldLimits.UsernameMaxLength));
    public static readonly TextMessage UsernameCharacters = new("account.username_characters");
    public static readonly TextMessage EmailTaken = new("account.email_taken");
    public static readonly TextMessage EmailRequired = new("account.email_required");
    public static readonly TextMessage EmailLength = TextMessage.With("account.email_length", ("max", FieldLimits.EmailMaxLength));
    public static readonly TextMessage EmailInvalid = new("account.email_invalid");
    public static readonly TextMessage PasswordRequired = new("account.password_required");
    public static readonly TextMessage PasswordLength = TextMessage.With("account.password_length", ("min", FieldLimits.PasswordMinLength), ("max", FieldLimits.PasswordMaxLength));
    public static readonly TextMessage RoleInvalid = new("account.role_invalid");
    public static readonly TextMessage RoleOwn = new("account.role_own");
    public static readonly TextMessage PasswordWeak = new("account.password_weak");
}
