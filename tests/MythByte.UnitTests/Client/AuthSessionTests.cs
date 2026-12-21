using MythByte.Client.Session;
using MythByte.Shared.Accounts;

namespace MythByte.UnitTests.Client;

public class AuthSessionTests
{
    private readonly AuthSession _sut = new();

    [Fact]
    public void SignIn_Response_StoresTokenAndAccount()
    {
        var account = new AccountResponse { Id = Guid.NewGuid(), Username = "Mira", Email = "mira@example.com", Role = AccountRole.Player };

        _sut.SignIn(new AuthResponse { Token = "jwt", ExpiresAt = DateTime.UtcNow, Account = account });

        Assert.True(_sut.IsLoggedIn);
        Assert.Equal("jwt", _sut.Token);
        Assert.Same(account, _sut.Account);
    }

    [Fact]
    public void SignOut_AfterSignIn_ClearsSession()
    {
        _sut.SignIn(new AuthResponse
        {
            Token = "jwt",
            ExpiresAt = DateTime.UtcNow,
            Account = new AccountResponse { Id = Guid.NewGuid(), Username = "Mira", Email = "mira@example.com", Role = AccountRole.Player }
        });

        _sut.SignOut();

        Assert.False(_sut.IsLoggedIn);
        Assert.Null(_sut.Token);
        Assert.Null(_sut.Account);
    }
}
