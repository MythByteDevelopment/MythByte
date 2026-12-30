using Moq;
using MythByte.Client.Input;
using MythByte.Client.Screens;
using MythByte.Client.Ui;
using MythByte.Launcher.Distribution;
using MythByte.Launcher.Ui;
using MythByte.Launcher.Updates;

namespace MythByte.UnitTests.Client;

public class ScreenFitTests
{
    private readonly MeasuringCanvas _canvas = new();
    private readonly Mock<IInputService> _input = new();
    private readonly ButtonPrompts _prompts;

    public ScreenFitTests()
    {
        _prompts = new ButtonPrompts(_input.Object, InputMap.Default, TestTexts.English);
    }

    private void AssertEverythingFits()
    {
        Assert.NotEmpty(_canvas.Texts);
        Assert.All(_canvas.Texts, text => Assert.True(text.Panel.Contains(text.Area), $"'{text.Text}' {text.Area} falls outside {text.Panel}"));

        for (var index = 0; index < _canvas.Texts.Count; index++)
        {
            var text = _canvas.Texts[index];
            Assert.All(_canvas.Texts.Skip(index + 1), other => Assert.False(text.Area.Intersects(other.Area), $"'{text.Text}' {text.Area} overlaps '{other.Text}' {other.Area}"));
        }
    }

    [Theory]
    [InlineData("title")]
    [InlineData("login")]
    [InlineData("register")]
    [InlineData("world")]
    [InlineData("pause")]
    [InlineData("bug_report")]
    [InlineData("connecting")]
    [InlineData("update")]
    public void Draw_EveryScreen_KeepsTextInsidePanels(string screen)
    {
        var sut = ScreenSamples.Create(screen, _prompts, TestTexts.English);

        sut.Draw(_canvas);

        AssertEverythingFits();
    }

    [Theory]
    [InlineData("W")]
    [InlineData("i")]
    [InlineData("a long description ")]
    public void Draw_FullTextFields_KeepsTextInsideFields(string typed)
    {
        var sut = (BugReportScreen)ScreenSamples.Create("bug_report", _prompts, TestTexts.English);
        foreach (var field in sut.Fields)
            field.Type(string.Concat(Enumerable.Repeat(typed, field.MaxLength)));

        sut.Draw(_canvas);

        AssertEverythingFits();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Draw_OnScreenKeyboard_KeepsTextInsideKeys(bool upperCase)
    {
        var sut = new OnScreenKeyboard(TestTexts.English);
        sut.Open(new TextField("login.name", 100) { Value = new string('W', 100) });
        if (upperCase)
        {
            _input.Setup(i => i.IsGamePadPressed(GameAction.Shift)).Returns(true);
            sut.Update(_input.Object);
        }

        sut.Draw(_canvas, Mock.Of<IButtonPrompts>(), true);

        AssertEverythingFits();
    }

    [Fact]
    public void Draw_OnScreenKeyboardWithGamePad_KeepsPromptsOnTheScreen()
    {
        _input.Setup(i => i.ActiveDevice).Returns(InputDevice.GamePad);
        var sut = new OnScreenKeyboard(TestTexts.English);
        sut.Open(new TextField("login.name", 100));

        sut.Draw(_canvas, _prompts, true);

        Assert.All(_canvas.Texts, text => Assert.InRange(text.Area.Left, 0, _canvas.Width - text.Area.Width));
    }

    [Theory]
    [InlineData(LauncherPhase.Checking, "Looking for updates...")]
    [InlineData(LauncherPhase.Downloading, "Downloading...")]
    [InlineData(LauncherPhase.Stopped, "The update could not be downloaded because there is no connection with the internet. Check your connection and try again, or play with the version that is installed on this computer.")]
    public void Draw_Launcher_KeepsTextInsideButtons(LauncherPhase phase, string message)
    {
        var state = new LauncherState(phase, message, new SemanticVersion(1, 10, 0));
        var sut = new LauncherScreen(Mock.Of<ILauncherSession>(s => s.State == state), _prompts);

        sut.Draw(_canvas);

        AssertEverythingFits();
    }
}
