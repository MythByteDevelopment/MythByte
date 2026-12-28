using Microsoft.Xna.Framework.Input;
using Moq;
using MythByte.Client.Api;
using MythByte.Client.Input;
using MythByte.Client.Screens;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Shared.Accounts;
using MythByte.Shared.Responses;

namespace MythByte.UnitTests.Client;

public class RegisterScreenTests
{
    private readonly Mock<IScreenManager> _screens = new();
    private readonly Mock<IScreenFactory> _factory = new();
    private readonly Mock<IAuthSession> _session = new();
    private readonly Mock<IApiClient> _api = new();
    private readonly Mock<IInputService> _input = new();
    private readonly RegisterScreen _sut;

    public RegisterScreenTests()
    {
        _sut = new RegisterScreen(_screens.Object, _factory.Object, _session.Object, _api.Object, Mock.Of<IButtonPrompts>(), TestTexts.English);
    }

    private void FillIn(string username, string email, string password, string repeat)
    {
        foreach (var value in new[] { username, email, password, repeat })
        {
            _sut.Type(_input, value);
            _sut.Press(_input, Keys.Tab);
        }
    }

    [Fact]
    public void Update_ValidForm_RegistersWithTrimmedValues()
    {
        _api.Setup(a => a.RegisterAsync(It.IsAny<RegisterRequest>())).ReturnsAsync(ApiResponse<AuthResponse>.Fail(AccountMessages.UsernameTaken));
        FillIn(" Mira ", " mira@example.com ", "Secret123", "Secret123");

        _sut.Press(_input, Keys.Enter);

        _api.Verify(a => a.RegisterAsync(It.Is<RegisterRequest>(r => r.Username == "Mira" && r.Email == "mira@example.com" && r.Password == "Secret123")), Times.Once);
    }

    [Fact]
    public void Update_PasswordsDiffer_ShowsMessageWithoutCallingApi()
    {
        FillIn("Mira", "mira@example.com", "Secret123", "Secret124");

        _sut.Press(_input, Keys.Enter);

        Assert.Equal("The passwords do not match.", _sut.Message);
        _api.Verify(a => a.RegisterAsync(It.IsAny<RegisterRequest>()), Times.Never);
    }

    [Fact]
    public void Update_WeakPassword_ShowsRuleMessage()
    {
        FillIn("Mira", "mira@example.com", "password", "password");

        _sut.Press(_input, Keys.Enter);

        Assert.Equal("Password needs an upper case letter, a lower case letter and a digit.", _sut.Message);
    }

    [Fact]
    public void Update_RegisterFails_ShowsApiMessage()
    {
        _api.Setup(a => a.RegisterAsync(It.IsAny<RegisterRequest>())).ReturnsAsync(ApiResponse<AuthResponse>.Fail(AccountMessages.EmailTaken));
        FillIn("Mira", "mira@example.com", "Secret123", "Secret123");
        _sut.Press(_input, Keys.Enter);

        _sut.Idle(_input);

        Assert.Equal(TestTexts.English.Get(AccountMessages.EmailTaken), _sut.Message);
    }

    [Fact]
    public void Update_RegisterSucceeds_SignsInAndConnects()
    {
        var auth = new AuthResponse
        {
            Token = "jwt",
            ExpiresAt = DateTime.UtcNow.AddHours(1),
            Account = new AccountResponse { Id = Guid.NewGuid(), Username = "Mira", Email = "mira@example.com", Role = AccountRole.Player }
        };
        var world = new Mock<IScreen>().Object;
        _factory.Setup(f => f.CreateConnecting()).Returns(world);
        _api.Setup(a => a.RegisterAsync(It.IsAny<RegisterRequest>())).ReturnsAsync(ApiResponse<AuthResponse>.Ok(auth));
        FillIn("Mira", "mira@example.com", "Secret123", "Secret123");
        _sut.Press(_input, Keys.Enter);

        _sut.Idle(_input);

        _session.Verify(s => s.SignIn(auth), Times.Once);
        _screens.Verify(s => s.Replace(world), Times.Once);
    }

    [Fact]
    public void Update_Escape_ReturnsToLogin()
    {
        var login = new Mock<IScreen>().Object;
        _factory.Setup(f => f.CreateLogin()).Returns(login);

        _sut.Press(_input, Keys.Escape);

        _screens.Verify(s => s.Replace(login), Times.Once);
    }
}
