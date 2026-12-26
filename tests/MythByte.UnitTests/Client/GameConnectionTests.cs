using Moq;
using MythByte.Client.Connections;
using MythByte.Networking.Transport;
using MythByte.Shared.Network;
using MythByte.Shared.Versioning;

namespace MythByte.UnitTests.Client;

public class GameConnectionTests
{
    private readonly Mock<IClientTransport> _transport = new();
    private readonly GameConnection _sut;

    public GameConnectionTests()
    {
        _sut = new GameConnection(_transport.Object, Microsoft.Extensions.Options.Options.Create(ConnectingScreenTests.Options()));
    }

    private void ConnectAndPoll()
    {
        _sut.Connect();
        SpinWait.SpinUntil(() =>
        {
            _sut.Poll();
            return _transport.Invocations.Any(invocation => invocation.Method.Name == nameof(IClientTransport.Connect));
        }, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void Connect_KnownHost_SendsProtocolAndClientVersion()
    {
        ConnectAndPoll();

        var expected = new ConnectRequest(Protocol.Version, AppVersion.Of(typeof(GameConnection).Assembly));
        _transport.Verify(t => t.Connect("127.0.0.1", 7780, expected, 10000), Times.Once);
        Assert.Equal(GameConnectionStatus.Connecting, _sut.Status);
    }

    [Fact]
    public void Poll_TransportConnected_IsConnected()
    {
        ConnectAndPoll();

        _transport.Raise(t => t.Connected += null);

        Assert.Equal(GameConnectionStatus.Connected, _sut.Status);
    }

    [Fact]
    public void Poll_ServerRejects_KeepsRejection()
    {
        var rejection = new ConnectRejected(RejectReason.OutdatedClient, "Update your client to v1.2.3.");
        ConnectAndPoll();

        _transport.Raise(t => t.Disconnected += null, DisconnectCause.Rejected, rejection);

        Assert.Equal(GameConnectionStatus.Rejected, _sut.Status);
        Assert.Equal(rejection, _sut.Rejection);
    }

    [Fact]
    public void Poll_ConnectionFails_IsDisconnected()
    {
        ConnectAndPoll();

        _transport.Raise(t => t.Disconnected += null, DisconnectCause.ConnectionFailed, null!);

        Assert.Equal(GameConnectionStatus.Disconnected, _sut.Status);
        Assert.Null(_sut.Rejection);
    }

    [Fact]
    public void Connect_AfterRejection_ClearsRejection()
    {
        ConnectAndPoll();
        _transport.Raise(t => t.Disconnected += null, DisconnectCause.Rejected, new ConnectRejected(RejectReason.OutdatedClient, "Update."));

        _sut.Connect();

        Assert.Null(_sut.Rejection);
        Assert.Equal(GameConnectionStatus.Connecting, _sut.Status);
    }
}
