using Microsoft.Xna.Framework;
using Moq;
using MythByte.Client.Api;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Maps;
using MythByte.Client.Rendering;
using MythByte.Client.Screens;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Shared.Localization;
using MythByte.UnitTests.Shared;

namespace MythByte.UnitTests.Client;

public class ScreenTextTests
{
    private readonly Mock<ILocalizer> _texts = new();
    private readonly Mock<ICanvas> _canvas = new();
    private readonly Mock<IInputService> _input = new();
    private readonly List<string> _drawn = [];
    private readonly ButtonPrompts _prompts;

    public ScreenTextTests()
    {
        _texts.Setup(t => t.Get(It.IsAny<string>(), It.IsAny<(string, object)[]>())).Returns((string key, (string, object)[] _) => $"[{key}]");
        _texts.Setup(t => t.Get(It.IsAny<TextMessage>(), It.IsAny<string?>())).Returns((TextMessage message, string? _) => $"[{message.Key}]");
        _canvas.Setup(c => c.Width).Returns(1920);
        _canvas.Setup(c => c.Height).Returns(1080);
        _canvas.Setup(c => c.Text(It.IsAny<string>(), It.IsAny<Vector2>(), It.IsAny<int>(), It.IsAny<Color>()))
            .Callback((string text, Vector2 _, int _, Color _) => _drawn.Add(text));
        _canvas.Setup(c => c.TextCentered(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>(), It.IsAny<Color>()))
            .Callback((string text, int _, int _, Color _) => _drawn.Add(text));
        _prompts = new ButtonPrompts(_input.Object, InputMap.Default, _texts.Object);
    }

    private IScreen Create(string screen)
    {
        var screens = Mock.Of<IScreenManager>();
        var factory = Mock.Of<IScreenFactory>();

        return screen switch
        {
            "title" => new TitleScreen(screens, factory, _prompts, _texts.Object),
            "login" => new LoginScreen(screens, factory, Mock.Of<IAuthSession>(), Mock.Of<IApiClient>(), _prompts, _texts.Object),
            "register" => new RegisterScreen(screens, factory, Mock.Of<IAuthSession>(), Mock.Of<IApiClient>(), _prompts, _texts.Object),
            "world" => new WorldScreen(screens, factory, Mock.Of<IMapLoader>(m => m.Load(It.IsAny<string>()) == TestMaps.Create(5, 5, null, null, 2, 2)), TestTexts.Options(), _prompts),
            "pause" => new PauseMenuScreen(screens, factory, _prompts, _texts.Object),
            _ => throw new ArgumentOutOfRangeException(nameof(screen), screen, null)
        };
    }

    private void AssertOnlyKeysDrawn()
    {
        var literals = _drawn.Where(text => text.Any(char.IsLetter) && !text.StartsWith('['));

        Assert.Contains(_drawn, text => text.StartsWith('['));
        Assert.Empty(literals);
    }

    [Theory]
    [InlineData("title")]
    [InlineData("login")]
    [InlineData("register")]
    [InlineData("world")]
    [InlineData("pause")]
    public void Draw_EveryScreen_TakesAllTextsFromLocalizer(string screen)
    {
        var sut = Create(screen);

        sut.Draw(_canvas.Object);

        AssertOnlyKeysDrawn();
    }

    [Theory]
    [InlineData("login")]
    [InlineData("register")]
    public void Draw_FormWithProblem_TakesProblemFromLocalizer(string screen)
    {
        var sut = (FormScreen)Create(screen);
        sut.PressGamePad(_input, GameAction.Up, GameAction.Up, GameAction.Confirm);

        sut.Draw(_canvas.Object);

        Assert.NotNull(sut.Message);
        Assert.Contains(sut.Message, _drawn);
    }

    [Fact]
    public void Draw_OnScreenKeyboard_TakesCommandsFromLocalizer()
    {
        var sut = new OnScreenKeyboard(_texts.Object);
        sut.Open(new TextField("test.name", 10));

        sut.Draw(_canvas.Object, _prompts, false);

        Assert.DoesNotContain(_drawn, text => text.Length > 1 && !text.StartsWith('['));
        Assert.Contains("[keyboard.done]", _drawn);
    }
}
