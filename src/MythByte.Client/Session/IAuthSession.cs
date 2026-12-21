using MythByte.Shared.Accounts;

namespace MythByte.Client.Session;

public interface IAuthSession
{
    string? Token { get; }
    AccountResponse? Account { get; }
    bool IsLoggedIn { get; }
    void SignIn(AuthResponse response);
    void SignOut();
}
