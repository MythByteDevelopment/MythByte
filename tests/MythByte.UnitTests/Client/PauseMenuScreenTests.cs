using Moq;
using MythByte.Client.Connections;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Screens;
using MythByte.Client.Session;
using MythByte.Client.Ui;
using MythByte.Client.World;

namespace MythByte.UnitTests.Client;

public class PauseMenuScreenTests
{
    private readonly Mock<IScreenManager> _screens = new();
    private readonly Mock<IScreenFactory> _factory = new();
    private readonly Mock<IInputService> _input = new();
    private readonly Mock<IGameConnection> _connection = new();
    private readonly IWorldScene _scene = Mock.Of<IWorldScene>();
    private PauseMenuScreen _sut;

    public PauseMenuScreenTests()
    {
        _sut = Create(false);
    }

    private PauseMenuScreen Create(bool isLoggedIn) =>
        new(_screens.Object, _factory.Object, Mock.Of<IButtonPrompts>(), _connection.Object, Mock.Of<IAuthSession>(s => s.IsLoggedIn == isLoggedIn), TestTexts.English, _scene);

    private void Press(GameAction action)
    {
        _input.Reset();
        _input.Setup(i => i.IsPressed(action)).Returns(true);
        _sut.Update(0.016f, _input.Object);
    }

    [Fact]
    public void Update_UpOnFirstItem_WrapsToLastItem()
    {
        Press(GameAction.Up);

        Assert.Equal(2, _sut.SelectedIndex);
    }

    [Fact]
    public void Update_DownOnLastItem_WrapsToFirstItem()
    {
        Press(GameAction.Down);
        Press(GameAction.Down);

        Press(GameAction.Down);

        Assert.Equal(0, _sut.SelectedIndex);
    }

    [Fact]
    public void Update_Back_PopsMenu()
    {
        Press(GameAction.Back);

        _screens.Verify(s => s.Pop(), Times.Once);
    }

    [Fact]
    public void Update_ConfirmOnResume_PopsMenu()
    {
        Press(GameAction.Confirm);

        _screens.Verify(s => s.Pop(), Times.Once);
    }

    [Fact]
    public void Update_ConfirmOnTitleScreen_ReplacesWithTitle()
    {
        var title = new Mock<IScreen>().Object;
        _factory.Setup(f => f.CreateTitle()).Returns(title);
        Press(GameAction.Down);

        Press(GameAction.Confirm);

        _screens.Verify(s => s.Replace(title), Times.Once);
    }

    [Fact]
    public void Update_ConfirmOnQuit_RequestsExit()
    {
        Press(GameAction.Up);

        Press(GameAction.Confirm);

        _screens.Verify(s => s.RequestExit(), Times.Once);
    }

    [Fact]
    public void Update_ConfirmOnTitleScreen_Disconnects()
    {
        Press(GameAction.Down);

        Press(GameAction.Confirm);

        _connection.Verify(c => c.Disconnect(), Times.Once);
    }

    [Fact]
    public void Items_NotLoggedIn_HideReportBug()
    {
        Assert.DoesNotContain(UiTexts.PauseReportBug, _sut.Items);
    }

    [Fact]
    public void Update_ConfirmOnReportBug_PushesReportForTheScene()
    {
        var report = new Mock<IScreen>().Object;
        _factory.Setup(f => f.CreateBugReport(_scene)).Returns(report);
        _sut = Create(true);
        Press(GameAction.Down);

        Press(GameAction.Confirm);

        _screens.Verify(s => s.Push(report), Times.Once);
    }
}
