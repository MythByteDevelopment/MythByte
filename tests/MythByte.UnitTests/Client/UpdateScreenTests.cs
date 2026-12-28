using Moq;
using MythByte.Client.Input;
using MythByte.Client.Localization;
using MythByte.Client.Screens;
using MythByte.Client.Ui;
using MythByte.Client.Updates;

namespace MythByte.UnitTests.Client;

public class UpdateScreenTests
{
    private readonly Mock<IScreenManager> _screens = new();
    private readonly Mock<IScreenFactory> _factory = new();
    private readonly Mock<ILauncherStarter> _launcher = new();
    private readonly IScreen _title = Mock.Of<IScreen>();

    public UpdateScreenTests()
    {
        _factory.Setup(f => f.CreateTitle()).Returns(_title);
    }

    private UpdateScreen Create(bool launcherAvailable)
    {
        _launcher.Setup(l => l.IsAvailable).Returns(launcherAvailable);
        return new UpdateScreen(_screens.Object, _factory.Object, _launcher.Object, Mock.Of<IButtonPrompts>(), TestTexts.English, "Update your client to v1.2.3.");
    }

    private static void Press(UpdateScreen screen, GameAction action)
    {
        var input = new Mock<IInputService>();
        input.Setup(i => i.IsPressed(action)).Returns(true);
        screen.Update(0.016f, input.Object);
    }

    [Fact]
    public void Update_ConfirmOnUpdateNow_StartsLauncherAndExits()
    {
        _launcher.Setup(l => l.TryStart()).Returns(true);
        var sut = Create(launcherAvailable: true);

        Press(sut, GameAction.Confirm);

        _launcher.Verify(l => l.TryStart(), Times.Once);
        _screens.Verify(s => s.RequestExit(), Times.Once);
    }

    [Fact]
    public void Update_LauncherDoesNotStart_StaysAndShowsWhereToDownload()
    {
        _launcher.Setup(l => l.TryStart()).Returns(false);
        var sut = Create(launcherAvailable: true);

        Press(sut, GameAction.Confirm);

        _screens.Verify(s => s.RequestExit(), Times.Never);
        Assert.Contains("could not be started", sut.Message);
        Assert.Equal([UiTexts.UpdateTitleScreen], sut.Items);
    }

    [Fact]
    public void Update_NoLauncher_OnlyOffersTitleAndShowsWhereToDownload()
    {
        var sut = Create(launcherAvailable: false);

        Press(sut, GameAction.Confirm);

        Assert.StartsWith("Update your client to v1.2.3.", sut.Message);
        Assert.Contains("github.com", sut.Message);
        _launcher.Verify(l => l.TryStart(), Times.Never);
        _screens.Verify(s => s.Replace(_title), Times.Once);
    }

    [Fact]
    public void Update_DownAndConfirm_ReturnsToTitle()
    {
        var sut = Create(launcherAvailable: true);
        Press(sut, GameAction.Down);

        Press(sut, GameAction.Confirm);

        _screens.Verify(s => s.Replace(_title), Times.Once);
    }

    [Fact]
    public void Update_Back_ReturnsToTitle()
    {
        var sut = Create(launcherAvailable: true);

        Press(sut, GameAction.Back);

        _screens.Verify(s => s.Replace(_title), Times.Once);
    }
}
