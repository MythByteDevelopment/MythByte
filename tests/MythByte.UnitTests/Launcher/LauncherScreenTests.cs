using Microsoft.Xna.Framework;
using Moq;
using MythByte.Client.Input;
using MythByte.Client.Ui;
using MythByte.Launcher.Distribution;
using MythByte.Launcher.Ui;
using MythByte.Launcher.Updates;

namespace MythByte.UnitTests.Launcher;

public class LauncherScreenTests
{
    private readonly Mock<ILauncherSession> _session = new();
    private readonly LauncherScreen _sut;
    private int _closeRequests;

    public LauncherScreenTests()
    {
        _sut = new LauncherScreen(_session.Object, Mock.Of<IButtonPrompts>());
        _sut.CloseRequested += () => _closeRequests++;
    }

    private void Show(LauncherPhase phase, bool installed = true) =>
        _session.Setup(s => s.State).Returns(new LauncherState(phase, "Message", installed ? new SemanticVersion(1, 0, 0) : null));

    private void Press(GameAction action)
    {
        var input = new Mock<IInputService>();
        input.Setup(i => i.IsPressed(action)).Returns(true);
        _sut.Update(input.Object, null);
    }

    [Theory]
    [InlineData(LauncherPhase.Checking, true, new[] { LauncherButton.Cancel })]
    [InlineData(LauncherPhase.Downloading, true, new[] { LauncherButton.Cancel })]
    [InlineData(LauncherPhase.Installing, true, new LauncherButton[0])]
    [InlineData(LauncherPhase.Starting, true, new LauncherButton[0])]
    [InlineData(LauncherPhase.Stopped, true, new[] { LauncherButton.TryAgain, LauncherButton.Play, LauncherButton.Quit })]
    [InlineData(LauncherPhase.Stopped, false, new[] { LauncherButton.TryAgain, LauncherButton.Quit })]
    public void Buttons_PerPhase_ShowsWhatIsPossible(LauncherPhase phase, bool installed, LauncherButton[] expected)
    {
        Show(phase, installed);

        Assert.Equal(expected, _sut.Buttons);
    }

    [Fact]
    public void Update_BackWhileDownloading_Cancels()
    {
        Show(LauncherPhase.Downloading);

        Press(GameAction.Back);

        _session.Verify(s => s.Cancel(), Times.Once);
    }

    [Fact]
    public void Update_ConfirmAfterProblem_TriesAgain()
    {
        Show(LauncherPhase.Stopped);

        Press(GameAction.Confirm);

        _session.Verify(s => s.Start(), Times.Once);
    }

    [Fact]
    public void Update_RightAndConfirmAfterProblem_PlaysInstalledVersion()
    {
        Show(LauncherPhase.Stopped);
        Press(GameAction.Right);

        Press(GameAction.Confirm);

        _session.Verify(s => s.Play(), Times.Once);
    }

    [Fact]
    public void Update_ClickOnQuit_RequestsClose()
    {
        Show(LauncherPhase.Stopped);

        _sut.Update(Mock.Of<IInputService>(), LauncherScreen.ButtonArea(2, 3).Center);

        Assert.Equal(1, _closeRequests);
    }

    [Fact]
    public void Update_ClickNextToButtons_DoesNothing()
    {
        Show(LauncherPhase.Stopped);

        _sut.Update(Mock.Of<IInputService>(), new Point(5, 5));

        Assert.Equal(0, _closeRequests);
        _session.Verify(s => s.Start(), Times.Never);
        _session.Verify(s => s.Play(), Times.Never);
    }

    [Fact]
    public void Update_Finished_RequestsClose()
    {
        Show(LauncherPhase.Finished);

        _sut.Update(Mock.Of<IInputService>(), null);

        Assert.Equal(1, _closeRequests);
    }
}
