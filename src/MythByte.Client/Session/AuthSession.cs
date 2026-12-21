using MythByte.Shared.Accounts;

namespace MythByte.Client.Session;

public class AuthSession : IAuthSession
{
    public string? Token { get; private set; }
    public AccountResponse? Account { get; private set; }
    public bool IsLoggedIn => Token is not null;

    public void SignIn(AuthResponse response)
    {
        Token = response.Token;
        Account = response.Account;
    }

    public void SignOut()
    {
        Token = null;
        Account = null;
    }
}
