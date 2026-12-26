namespace MythByte.Shared.Accounts;

public static class AccountMessages
{
    public const string InvalidCredentials = "Wrong username, email or password.";
    public const string LoginLocked = "Too many failed logins. Try again later.";
    public const string UsernameTaken = "That username is already taken.";
    public const string EmailTaken = "An account with that email already exists.";
    public const string NotLoggedIn = "You need to log in first.";
    public const string Forbidden = "You are not allowed to do that.";
    public const string TooManyRequests = "Too many requests. Try again in a minute.";
    public const string UnexpectedError = "Something went wrong. Try again later.";
    public const string ServerUnreachable = "Cannot reach the MythByte server.";
}
