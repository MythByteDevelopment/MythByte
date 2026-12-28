using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Moq;
using MythByte.Client.Api;
using MythByte.Client.Input;
using MythByte.Client.Rendering;
using MythByte.Client.Screens;
using MythByte.Client.Ui;
using MythByte.Client.World;
using MythByte.Shared.BugReports;
using MythByte.Shared.Responses;

namespace MythByte.UnitTests.Client;

public class BugReportScreenTests
{
    private static readonly byte[] Screenshot = [0xFF, 0xD8, 0xFF];

    private readonly Mock<IScreenManager> _screens = new();
    private readonly Mock<IApiClient> _api = new();
    private readonly Mock<IScreenshots> _screenshots = new();
    private readonly Mock<IWorldScene> _scene = new();
    private readonly Mock<IInputService> _input = new();
    private readonly BugReportScreen _sut;
    private CreateBugReportRequest? _sent;

    public BugReportScreenTests()
    {
        _scene.Setup(s => s.MapName).Returns("caves/mine");
        _scene.Setup(s => s.PlayerTile).Returns(new Point(12, 8));
        _screenshots.Setup(s => s.Take(_scene.Object.Draw)).Returns(Screenshot);
        Respond(ApiResponse<bool>.Ok(true));
        _sut = new BugReportScreen(_screens.Object, _api.Object, _screenshots.Object, Mock.Of<IButtonPrompts>(), TestTexts.English, _scene.Object);
    }

    private void Respond(ApiResponse<bool> response) =>
        _api.Setup(a => a.CreateBugReportAsync(It.IsAny<CreateBugReportRequest>())).Callback<CreateBugReportRequest>(r => _sent = r).ReturnsAsync(response);

    private void FillIn(string title = "Stuck", string description = "In a wall.")
    {
        _sut.Type(_input, title);
        _sut.Press(_input, Keys.Tab);
        _sut.Type(_input, description);
        _sut.Press(_input, Keys.Enter);
    }

    private void SendReport()
    {
        FillIn();
        _sut.Press(_input, Keys.Down);
        _sut.Press(_input, Keys.Enter);
        _sut.Idle(_input);
    }

    [Fact]
    public void Update_FilledInForm_SendsReportWithAutomaticDetails()
    {
        FillIn(" Stuck ", " In a wall. ");
        _sut.Press(_input, Keys.Right);
        _sut.Press(_input, Keys.Down);

        _sut.Press(_input, Keys.Enter);

        _api.Verify(a => a.CreateBugReportAsync(It.IsAny<CreateBugReportRequest>()), Times.Exactly(1));
        Assert.Equal(("Stuck", "In a wall.", BugReportCategory.Graphics), (_sent!.Title, _sent.Description, _sent.Category));
        Assert.Equal(("caves/mine", 12, 8), (_sent.Map, _sent.PositionX, _sent.PositionY));
        Assert.False(string.IsNullOrWhiteSpace(_sent.Version));
        Assert.Equal(Screenshot, _sent.Screenshot);
    }

    [Fact]
    public void Update_EnterOnDescription_GoesToCategoryWithoutSending()
    {
        FillIn();

        Assert.Equal(2, _sut.FocusIndex);
        Assert.Equal(BugReportCategory.Gameplay, _sut.Category);
        _api.Verify(a => a.CreateBugReportAsync(It.IsAny<CreateBugReportRequest>()), Times.Never);
    }

    [Fact]
    public void Update_LeftOnFirstCategory_WrapsToLast()
    {
        FillIn();

        _sut.Press(_input, Keys.Left);

        Assert.Equal(BugReportCategory.Other, _sut.Category);
    }

    [Fact]
    public void Update_LeftOnField_KeepsCategory()
    {
        _sut.Press(_input, Keys.Left);

        Assert.Equal(BugReportCategory.Gameplay, _sut.Category);
    }

    [Fact]
    public void Update_EmptyTitle_ShowsProblemWithoutSending()
    {
        _sut.PressGamePad(_input, GameAction.Up, GameAction.Up, GameAction.Confirm);

        Assert.Equal("Title is required.", _sut.Message);
        _api.Verify(a => a.CreateBugReportAsync(It.IsAny<CreateBugReportRequest>()), Times.Never);
    }

    [Fact]
    public void Update_ReportSaved_ShowsConfirmationUntilClosed()
    {
        SendReport();

        Assert.True(_sut.IsSent);
        Assert.Empty(_sut.Fields);
        _screens.Verify(s => s.Pop(), Times.Never);

        _sut.Press(_input, Keys.Enter);

        _screens.Verify(s => s.Pop(), Times.Once);
        _api.Verify(a => a.CreateBugReportAsync(It.IsAny<CreateBugReportRequest>()), Times.Exactly(1));
    }

    [Fact]
    public void Update_ReportRefused_ShowsMessageAndKeepsText()
    {
        Respond(ApiResponse<bool>.Fail(BugReportMessages.TooSoon(4)));

        SendReport();

        Assert.False(_sut.IsSent);
        Assert.Equal("You already sent a bug report. You can send a new one in 4 min.", _sut.Message);
        Assert.Equal("Stuck", _sut.Fields[0].Value);
    }

    [Fact]
    public void Update_Escape_ReturnsToMenu()
    {
        _sut.Press(_input, Keys.Escape);

        _screens.Verify(s => s.Pop(), Times.Once);
    }

    [Fact]
    public void Update_GamePadOnly_SendsReport()
    {
        _sut.PressGamePad(_input, GameAction.Confirm, GameAction.Confirm, GameAction.Back, GameAction.Down);
        _sut.PressGamePad(_input, GameAction.Confirm, GameAction.Confirm, GameAction.Back, GameAction.Down);
        _sut.PressGamePad(_input, GameAction.Right, GameAction.Down, GameAction.Confirm);

        Assert.Equal(("q", "q", BugReportCategory.Graphics), (_sent!.Title, _sent.Description, _sent.Category));
    }
}
