using System.Security.Authentication;
using Microsoft.Extensions.Logging;
using Moq;
using MythByte.Application.Accounts;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Domain.Services;
using MythByte.Shared.Accounts;
using MythByte.Shared.Localization;

namespace MythByte.UnitTests.Application;

public class AuthServiceTests
{
    private static readonly DateTime ExpiresAt = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IUserRepository> _users = new();
    private readonly Mock<IPassword> _password = new();
    private readonly Mock<ITokenService> _tokens = new();
    private readonly Mock<ILoginLockout> _lockout = new();
    private readonly Mock<ILogger<AuthService>> _logger = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        _tokens.Setup(t => t.Create(It.IsAny<User>())).Returns(new IssuedToken("jwt", ExpiresAt));
        _password.Setup(p => p.Hash(It.IsAny<string>())).Returns("hashed");
        _lockout.Setup(l => l.TryStart(It.IsAny<string>())).Returns(true);
        _sut = new AuthService(_users.Object, _password.Object, _tokens.Object, _lockout.Object, _logger.Object);
    }

    private static RegisterRequest Register(string username = "Mira_01", string email = "Mira@Example.com", string password = "Secret123") =>
        new() { Username = username, Email = email, Password = password };

    private static User ExistingUser(UserRole role = UserRole.Player) => new()
    {
        Id = Guid.NewGuid(),
        Username = "Mira",
        Email = "mira@example.com",
        HashedPassword = "hashed",
        Role = role
    };

    [Fact]
    public async Task RegisterAsync_ValidRequest_StoresHashedPlayerAndReturnsToken()
    {
        User? saved = null;
        _users.Setup(u => u.AddAsync(It.IsAny<User>())).Callback<User>(u => saved = u).Returns(Task.CompletedTask);

        var result = await _sut.RegisterAsync(Register());

        _users.Verify(u => u.AddAsync(It.IsAny<User>()), Times.Exactly(1));
        Assert.NotNull(saved);
        Assert.Equal("Mira_01", saved.Username);
        Assert.Equal("mira@example.com", saved.Email);
        Assert.Equal("hashed", saved.HashedPassword);
        Assert.Equal(UserRole.Player, saved.Role);
        Assert.Equal("jwt", result.Token);
        Assert.Equal(ExpiresAt, result.ExpiresAt);
        Assert.Equal(AccountRole.Player, result.Account.Role);
    }

    [Fact]
    public async Task RegisterAsync_ValidRequest_NeverStoresPlainPassword()
    {
        User? saved = null;
        _users.Setup(u => u.AddAsync(It.IsAny<User>())).Callback<User>(u => saved = u).Returns(Task.CompletedTask);

        await _sut.RegisterAsync(Register());

        _password.Verify(p => p.Hash("Secret123"), Times.Exactly(1));
        Assert.NotEqual("Secret123", saved!.HashedPassword);
    }

    [Fact]
    public async Task RegisterAsync_UsernameTaken_ThrowsArgumentException()
    {
        _users.Setup(u => u.GetByUsernameAsync("Mira_01")).ReturnsAsync(ExistingUser());

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => _sut.RegisterAsync(Register()));

        Assert.Same(AccountMessages.UsernameTaken, TextErrors.TextOf(exception));
        _users.Verify(u => u.AddAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_EmailTaken_ThrowsArgumentException()
    {
        _users.Setup(u => u.GetByEmailAsync("mira@example.com")).ReturnsAsync(ExistingUser());

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => _sut.RegisterAsync(Register()));

        Assert.Same(AccountMessages.EmailTaken, TextErrors.TextOf(exception));
        _users.Verify(u => u.AddAsync(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task RegisterAsync_WeakPassword_ThrowsArgumentExceptionBeforeLookup()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.RegisterAsync(Register(password: "password")));

        _users.Verify(u => u.GetByUsernameAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_Username_ReturnsTokenWithRole()
    {
        var user = ExistingUser(UserRole.Admin);
        _users.Setup(u => u.GetByUsernameAsync("Mira")).ReturnsAsync(user);
        _password.Setup(p => p.Validate("Secret123", "hashed")).Returns(true);

        var result = await _sut.LoginAsync(new LoginRequest { Login = " Mira ", Password = "Secret123" });

        Assert.Equal("jwt", result.Token);
        Assert.Equal(AccountRole.Admin, result.Account.Role);
        _tokens.Verify(t => t.Create(user), Times.Exactly(1));
    }

    [Fact]
    public async Task LoginAsync_Email_LooksUpLowerCaseEmail()
    {
        _users.Setup(u => u.GetByEmailAsync("mira@example.com")).ReturnsAsync(ExistingUser());
        _password.Setup(p => p.Validate("Secret123", "hashed")).Returns(true);

        var result = await _sut.LoginAsync(new LoginRequest { Login = "MIRA@example.com", Password = "Secret123" });

        Assert.Equal("Mira", result.Account.Username);
        _users.Verify(u => u.GetByUsernameAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_UnknownUser_ThrowsAuthenticationException()
    {
        var exception = await Assert.ThrowsAsync<AuthenticationException>(() => _sut.LoginAsync(new LoginRequest { Login = "ghost", Password = "Secret123" }));

        Assert.Same(AccountMessages.InvalidCredentials, TextErrors.TextOf(exception));
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ThrowsAuthenticationException()
    {
        _users.Setup(u => u.GetByUsernameAsync("Mira")).ReturnsAsync(ExistingUser());
        _password.Setup(p => p.Validate("Wrong123", "hashed")).Returns(false);

        await Assert.ThrowsAsync<AuthenticationException>(() => _sut.LoginAsync(new LoginRequest { Login = "Mira", Password = "Wrong123" }));

        _tokens.Verify(t => t.Create(It.IsAny<User>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_DeletedUser_ThrowsAuthenticationException()
    {
        var user = ExistingUser();
        user.DeletedAt = ExpiresAt;
        _users.Setup(u => u.GetByUsernameAsync("Mira")).ReturnsAsync(user);
        _password.Setup(p => p.Validate("Secret123", "hashed")).Returns(true);

        await Assert.ThrowsAsync<AuthenticationException>(() => _sut.LoginAsync(new LoginRequest { Login = "Mira", Password = "Secret123" }));
    }

    [Fact]
    public async Task LoginAsync_EmptyLogin_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.LoginAsync(new LoginRequest { Login = " ", Password = "Secret123" }));
    }

    [Fact]
    public async Task LoginAsync_TooLongLogin_ThrowsArgumentExceptionBeforeCounting()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _sut.LoginAsync(new LoginRequest { Login = new string('a', 255), Password = "Secret123" }));

        _lockout.Verify(l => l.TryStart(It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task LoginAsync_LockedLogin_ThrowsLockedMessageWithoutCheckingPassword(bool accountExists)
    {
        _users.Setup(u => u.GetByUsernameAsync("Mira")).ReturnsAsync(accountExists ? ExistingUser() : null);
        _lockout.Setup(l => l.TryStart("Mira")).Returns(false);

        var exception = await Assert.ThrowsAsync<AuthenticationException>(() => _sut.LoginAsync(new LoginRequest { Login = "Mira", Password = "Secret123" }));

        Assert.Same(AccountMessages.LoginLocked, TextErrors.TextOf(exception));
        _password.Verify(p => p.Validate(It.IsAny<string>(), It.IsAny<string?>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_Success_ResetsUsernameAndEmail()
    {
        _users.Setup(u => u.GetByUsernameAsync("Mira")).ReturnsAsync(ExistingUser());
        _password.Setup(p => p.Validate("Secret123", "hashed")).Returns(true);

        await _sut.LoginAsync(new LoginRequest { Login = "Mira", Password = "Secret123" });

        _lockout.Verify(l => l.Reset("Mira"), Times.Exactly(1));
        _lockout.Verify(l => l.Reset("mira@example.com"), Times.Exactly(1));
        _lockout.Verify(l => l.Fail(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_CountsFailureForStoredUsername()
    {
        _users.Setup(u => u.GetByUsernameAsync("MIRA")).ReturnsAsync(ExistingUser());

        await Assert.ThrowsAsync<AuthenticationException>(() => _sut.LoginAsync(new LoginRequest { Login = "MIRA", Password = "Wrong123" }));

        _lockout.Verify(l => l.Fail("Mira"), Times.Exactly(1));
        _lockout.Verify(l => l.Reset(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_UnknownUser_StillChecksPasswordAndCountsFailure()
    {
        await Assert.ThrowsAsync<AuthenticationException>(() => _sut.LoginAsync(new LoginRequest { Login = "ghost", Password = "Secret123" }));

        _password.Verify(p => p.Validate("Secret123", null), Times.Exactly(1));
        _lockout.Verify(l => l.Fail("ghost"), Times.Exactly(1));
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task LoginAsync_FailedLogin_LogsOnlyWhenItLocks(bool locks, int warnings)
    {
        _lockout.Setup(l => l.Fail("ghost")).Returns(locks);

        await Assert.ThrowsAsync<AuthenticationException>(() => _sut.LoginAsync(new LoginRequest { Login = "ghost", Password = "Secret123" }));

        Assert.Equal(warnings, _logger.Invocations.Count(i => i.Method.Name == nameof(ILogger.Log) && i.Arguments[0] is LogLevel.Warning));
    }

    [Fact]
    public async Task GetAccountAsync_ExistingUser_ReturnsAccount()
    {
        var user = ExistingUser(UserRole.Moderator);
        _users.Setup(u => u.GetByIdAsync(user.Id)).ReturnsAsync(user);

        var result = await _sut.GetAccountAsync(user.Id);

        Assert.Equal(user.Id, result.Id);
        Assert.Equal(AccountRole.Moderator, result.Role);
    }

    [Fact]
    public async Task GetAccountAsync_MissingUser_ThrowsKeyNotFoundException()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => _sut.GetAccountAsync(Guid.NewGuid()));
    }
}
