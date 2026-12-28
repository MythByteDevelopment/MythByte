using Microsoft.Xna.Framework.Input;
using Moq;
using MythByte.Client.Api;
using MythByte.Client.Input;
using MythByte.Client.Screens;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Shared.Accounts;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;

namespace MythByte.UnitTests.Client;

public class LoginScreenTests
{
    private readonly Mock<IScreenManager> _screens = new();
    private readonly Mock<IScreenFactory> _factory = new();
    private readonly Mock<IAuthSession> _session = new();
    private readonly Mock<IApiClient> _api = new();
    private readonly Mock<IInputService> _input = new();
    private readonly LoginScreen _sut;

    public LoginScreenTests()
    {
        _sut = new LoginScreen(_screens.Object, _factory.Object, _session.Object, _api.Object, Mock.Of<IButtonPrompts>(), TestTexts.English);
    }

    private static AuthResponse Auth() => new()
    {
        Token = "jwt",
        ExpiresAt = DateTime.UtcNow.AddHours(1),
        Account = new AccountResponse { Id = Guid.NewGuid(), Username = "Mira", Email = "mira@example.com", Role = AccountRole.Player }
    };

    private void FillIn(string login, string password)
    {
        _sut.Type(_input, login);
        _sut.Press(_input, Keys.Tab);
        _sut.Type(_input, password);
    }

    [Fact]
    public void Update_TypedText_GoesIntoFocusedField()
    {
        _sut.Type(_input, "Mira");

        Assert.Equal("Mira", _sut.Fields[0].Value);
        Assert.Equal(string.Empty, _sut.Fields[1].Value);
    }

    [Fact]
    public void Update_TabOnLastItem_WrapsToFirstField()
    {
        for (var index = 0; index < 4; index++)
            _sut.Press(_input, Keys.Tab);

        Assert.Equal(0, _sut.FocusIndex);
    }

    [Fact]
    public void Update_EnterOnPassword_LogsInWithTrimmedLogin()
    {
        _api.Setup(a => a.LoginAsync(It.IsAny<LoginRequest>())).ReturnsAsync(ApiResponse<AuthResponse>.Ok(Auth()));
        FillIn(" Mira ", "Secret123");

        _sut.Press(_input, Keys.Enter);

        _api.Verify(a => a.LoginAsync(It.Is<LoginRequest>(r => r.Login == "Mira" && r.Password == "Secret123")), Times.Once);
    }

    [Fact]
    public void Update_LoginSucceeds_SignsInAndConnects()
    {
        var auth = Auth();
        var world = new Mock<IScreen>().Object;
        _factory.Setup(f => f.CreateConnecting()).Returns(world);
        _api.Setup(a => a.LoginAsync(It.IsAny<LoginRequest>())).ReturnsAsync(ApiResponse<AuthResponse>.Ok(auth));
        FillIn("Mira", "Secret123");
        _sut.Press(_input, Keys.Enter);

        _sut.Idle(_input);

        _session.Verify(s => s.SignIn(auth), Times.Once);
        _screens.Verify(s => s.Replace(world), Times.Once);
    }

    [Fact]
    public void Update_LoginFails_ShowsApiMessageAndStays()
    {
        _api.Setup(a => a.LoginAsync(It.IsAny<LoginRequest>())).ReturnsAsync(ApiResponse<AuthResponse>.Fail(AccountMessages.InvalidCredentials));
        FillIn("Mira", "Wrong123");
        _sut.Press(_input, Keys.Enter);

        _sut.Idle(_input);

        Assert.Equal(TestTexts.English.Get(AccountMessages.InvalidCredentials), _sut.Message);
        _session.Verify(s => s.SignIn(It.IsAny<AuthResponse>()), Times.Never);
        _screens.Verify(s => s.Replace(It.IsAny<IScreen>()), Times.Never);
    }

    [Fact]
    public void Update_LoginFailsWithUnknownKey_ShowsEnglishMessageFromApi()
    {
        _api.Setup(a => a.LoginAsync(It.IsAny<LoginRequest>())).ReturnsAsync(ApiResponse<AuthResponse>.Fail(new TextMessage("account.from_newer_server"), "Newer message."));
        FillIn("Mira", "Secret123");
        _sut.Press(_input, Keys.Enter);

        _sut.Idle(_input);

        Assert.Equal("Newer message.", _sut.Message);
    }

    [Fact]
    public void Update_LoginFailsWithoutKey_ShowsMessageFromApi()
    {
        _api.Setup(a => a.LoginAsync(It.IsAny<LoginRequest>())).ReturnsAsync(ApiResponse<AuthResponse>.Fail("Plain message."));
        FillIn("Mira", "Secret123");
        _sut.Press(_input, Keys.Enter);

        _sut.Idle(_input);

        Assert.Equal("Plain message.", _sut.Message);
    }

    [Fact]
    public void Update_LoginStillRunning_IsBusyAndIgnoresInput()
    {
        var pending = new TaskCompletionSource<ApiResponse<AuthResponse>>();
        _api.Setup(a => a.LoginAsync(It.IsAny<LoginRequest>())).Returns(pending.Task);
        FillIn("Mira", "Secret123");
        _sut.Press(_input, Keys.Enter);

        _sut.Type(_input, "x");

        Assert.True(_sut.IsBusy);
        Assert.Equal("Secret123", _sut.Fields[1].Value);
    }

    [Fact]
    public void Update_LoginThrows_ShowsServerUnreachable()
    {
        _api.Setup(a => a.LoginAsync(It.IsAny<LoginRequest>())).Returns(Task.FromException<ApiResponse<AuthResponse>>(new InvalidOperationException()));
        FillIn("Mira", "Secret123");
        _sut.Press(_input, Keys.Enter);

        _sut.Idle(_input);

        Assert.Equal(TestTexts.English.Get(ApiMessages.ServerUnreachable), _sut.Message);
    }

    [Fact]
    public void Update_EmptyPassword_ShowsMessageWithoutCallingApi()
    {
        _sut.Type(_input, "Mira");
        _sut.Press(_input, Keys.Tab);

        _sut.Press(_input, Keys.Enter);

        Assert.Equal("Password is required.", _sut.Message);
        _api.Verify(a => a.LoginAsync(It.IsAny<LoginRequest>()), Times.Never);
    }

    [Fact]
    public void Update_EnterOnCreateAccount_OpensRegister()
    {
        var register = new Mock<IScreen>().Object;
        _factory.Setup(f => f.CreateRegister()).Returns(register);
        _sut.Press(_input, Keys.Up);

        _sut.Press(_input, Keys.Enter);

        _screens.Verify(s => s.Replace(register), Times.Once);
    }

    [Fact]
    public void Update_Escape_ReturnsToTitle()
    {
        var title = new Mock<IScreen>().Object;
        _factory.Setup(f => f.CreateTitle()).Returns(title);

        _sut.Press(_input, Keys.Escape);

        _screens.Verify(s => s.Replace(title), Times.Once);
    }

    [Fact]
    public void Update_GamePadConfirmOnField_OpensKeyboardForThatField()
    {
        _sut.PressGamePad(_input, GameAction.Down, GameAction.Confirm);

        Assert.Same(_sut.Fields[1], _sut.Keyboard.Field);
    }

    [Fact]
    public void Update_GamePadOnly_LogsIn()
    {
        _api.Setup(a => a.LoginAsync(It.IsAny<LoginRequest>())).ReturnsAsync(ApiResponse<AuthResponse>.Ok(Auth()));
        _sut.PressGamePad(_input, GameAction.Confirm, GameAction.Confirm, GameAction.Right, GameAction.Confirm);
        _sut.PressGamePad(_input, GameAction.Up, GameAction.Up, GameAction.Left, GameAction.Confirm);
        _sut.PressGamePad(_input, GameAction.Confirm, GameAction.Shift, GameAction.Confirm);
        _sut.PressGamePad(_input, GameAction.Back, GameAction.Down);

        _sut.PressGamePad(_input, GameAction.Confirm);

        _api.Verify(a => a.LoginAsync(It.Is<LoginRequest>(r => r.Login == "qw" && r.Password == "Q")), Times.Once);
    }

    [Fact]
    public void Update_GamePadBackWithKeyboardOpen_ClosesKeyboardAndStays()
    {
        _sut.PressGamePad(_input, GameAction.Confirm);

        _sut.PressGamePad(_input, GameAction.Back);

        Assert.False(_sut.Keyboard.IsOpen);
        Assert.Equal(0, _sut.FocusIndex);
        _screens.Verify(s => s.Replace(It.IsAny<IScreen>()), Times.Never);
    }

    [Fact]
    public void Update_GamePadBack_ReturnsToTitle()
    {
        var title = new Mock<IScreen>().Object;
        _factory.Setup(f => f.CreateTitle()).Returns(title);

        _sut.PressGamePad(_input, GameAction.Back);

        _screens.Verify(s => s.Replace(title), Times.Once);
    }

    [Fact]
    public void Update_TypingWithKeyboardOpen_ClosesKeyboardAndTypes()
    {
        _sut.PressGamePad(_input, GameAction.Confirm);

        _sut.Type(_input, "m");

        Assert.False(_sut.Keyboard.IsOpen);
        Assert.Equal("m", _sut.Fields[0].Value);
    }
}
