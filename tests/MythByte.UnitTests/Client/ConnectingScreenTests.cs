using Moq;
using MythByte.Client.Connections;
using MythByte.Client.Input;
using MythByte.Client.Options;
using MythByte.Client.Screens;
using MythByte.Shared.Network;

namespace MythByte.UnitTests.Client;

public class ConnectingScreenTests
{
    private readonly Mock<IScreenManager> _screens = new();
    private readonly Mock<IScreenFactory> _factory = new();
    private readonly Mock<IGameConnection> _connection = new();
    private readonly IScreen _world = Mock.Of<IScreen>();
    private readonly IScreen _update = Mock.Of<IScreen>();
    private readonly ConnectingScreen _sut;

    public ConnectingScreenTests()
    {
        _factory.Setup(f => f.CreateWorld()).Returns(_world);
        _factory.Setup(f => f.CreateUpdate(It.IsAny<string>())).Returns(_update);
        _connection.Setup(c => c.Status).Returns(GameConnectionStatus.Connecting);
        _sut = new ConnectingScreen(_screens.Object, _factory.Object, _connection.Object, Microsoft.Extensions.Options.Options.Create(Options()), TestTexts.English);
        _sut.Update(0.016f, Mock.Of<IInputService>());
    }

    public static ClientOptions Options(int port = 7780, string startMap = "Content/Maps/test.tmj") => new()
    {
        WindowWidth = 1280,
        WindowHeight = 720,
        Fullscreen = false,
        TargetFramesPerSecond = 60,
        StartMap = startMap,
        ApiBaseUrl = "https://localhost:7390/",
        ApiTimeoutSeconds = 15,
        GameServerHost = "127.0.0.1",
        GameServerPort = port,
        ConnectTimeoutSeconds = 5,
        DisconnectTimeoutMilliseconds = 10000
    };

    private void Update(float seconds = 0.016f) => _sut.Update(seconds, Mock.Of<IInputService>());

    [Fact]
    public void Update_FirstFrame_Connects()
    {
        _connection.Verify(c => c.Connect(), Times.Once);
        _screens.Verify(s => s.Replace(It.IsAny<IScreen>()), Times.Never);
    }

    [Fact]
    public void Update_StillConnecting_Waits()
    {
        Update();

        _screens.Verify(s => s.Replace(It.IsAny<IScreen>()), Times.Never);
    }

    [Fact]
    public void Update_Connected_OpensWorld()
    {
        _connection.Setup(c => c.Status).Returns(GameConnectionStatus.Connected);

        Update();

        _screens.Verify(s => s.Replace(_world), Times.Once);
    }

    [Fact]
    public void Update_RejectedAsOutdated_OpensUpdateScreenWithServerMessage()
    {
        _connection.Setup(c => c.Status).Returns(GameConnectionStatus.Rejected);
        _connection.Setup(c => c.Rejection).Returns(new ConnectRejected(RejectReason.OutdatedClient, "Update your client to v1.2.3."));

        Update();

        _factory.Verify(f => f.CreateUpdate("Update your client to v1.2.3."), Times.Once);
        _screens.Verify(s => s.Replace(_update), Times.Once);
    }

    [Fact]
    public void Update_ServerOffline_OpensWorld()
    {
        _connection.Setup(c => c.Status).Returns(GameConnectionStatus.Disconnected);

        Update();

        _screens.Verify(s => s.Replace(_world), Times.Once);
    }

    [Fact]
    public void Update_NoAnswerWithinTimeout_DisconnectsAndOpensWorld()
    {
        Update(5f);

        _connection.Verify(c => c.Disconnect(), Times.Once);
        _screens.Verify(s => s.Replace(_world), Times.Once);
    }
}
