using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using MythByte.GameServer.Connections;
using MythByte.GameServer.Options;
using MythByte.GameServer.Packets;
using MythByte.Networking.Packets;
using MythByte.Networking.Transport;
using MythByte.Shared.Network;
using MythByte.Shared.Network.Packets;

namespace MythByte.UnitTests.GameServer;

public class PacketReceiverTests
{
    private const int PeerId = 10;
    private static readonly PlayerConnection Connection = new(PeerId, 1, "1.0.0", DateTime.UtcNow);

    private readonly Mock<IServerTransport> _transport = new();
    private readonly Mock<IConnectionManager> _connections = new();
    private readonly Mock<IPacketHandlers> _handlers = new();
    private readonly MutableTimeProvider _time = new(new DateTimeOffset(2026, 12, 19, 12, 0, 0, TimeSpan.Zero));
    private readonly PacketReceiver _sut;

    public PacketReceiverTests()
    {
        var options = Microsoft.Extensions.Options.Options.Create(new GameServerOptions
        {
            Port = 7780,
            TickRate = 20,
            MaxPlayers = 50,
            DisconnectTimeoutMilliseconds = 10000,
            MaxPacketsPerSecond = 3,
            ThrottledSecondsBeforeKick = 2
        });
        _connections.Setup(connections => connections.Find(PeerId)).Returns(Connection);
        _handlers.Setup(handlers => handlers.TryHandle(It.IsAny<PlayerConnection>(), It.IsAny<IPacket>())).Returns(true);
        _sut = new PacketReceiver(_transport.Object, _connections.Object, _handlers.Object, options, _time, NullLogger<PacketReceiver>.Instance);
    }

    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static PacketReadResult Valid(IPacket packet) => PacketReadResult.Ok(packet, 8);

    [Fact]
    public void Receive_ClientPacket_PassesToHandlers()
    {
        var packet = new ChatSend("Hi");

        _sut.Receive(PeerId, Valid(packet));

        _handlers.Verify(handlers => handlers.TryHandle(Connection, packet), Times.Exactly(1));
    }

    [Fact]
    public void Receive_UnknownPeer_IsIgnored()
    {
        _sut.Receive(99, Valid(new ChatSend("Hi")));

        _handlers.Verify(handlers => handlers.TryHandle(It.IsAny<PlayerConnection>(), It.IsAny<IPacket>()), Times.Never);
    }

    [Theory]
    [InlineData(PacketError.TooLarge)]
    [InlineData(PacketError.Malformed)]
    [InlineData(PacketError.UnknownType)]
    [InlineData(PacketError.Empty)]
    public void Receive_UnreadablePacket_IsDropped(PacketError error)
    {
        _sut.Receive(PeerId, PacketReadResult.Fail(error, 4000));

        _handlers.Verify(handlers => handlers.TryHandle(It.IsAny<PlayerConnection>(), It.IsAny<IPacket>()), Times.Never);
    }

    [Fact]
    public void Receive_ServerOnlyPacket_IsDropped()
    {
        _sut.Receive(PeerId, Valid(new ChatMessage(1, "Jochem", "Fake")));

        _handlers.Verify(handlers => handlers.TryHandle(It.IsAny<PlayerConnection>(), It.IsAny<IPacket>()), Times.Never);
    }

    [Fact]
    public void Receive_HandlerRejectsInvalidPacket_DoesNotThrow()
    {
        _handlers.Setup(handlers => handlers.TryHandle(It.IsAny<PlayerConnection>(), It.IsAny<IPacket>())).Throws(new ArgumentException("bad"));

        var exception = Record.Exception(() => _sut.Receive(PeerId, Valid(new ChatSend(" "))));

        Assert.Null(exception);
    }

    [Fact]
    public void Receive_AboveRateLimit_DropsExtraPackets()
    {
        for (var i = 0; i < 5; i++)
            _sut.Receive(PeerId, Valid(new ChatSend("Hi")));

        _handlers.Verify(handlers => handlers.TryHandle(It.IsAny<PlayerConnection>(), It.IsAny<IPacket>()), Times.Exactly(3));
        _transport.Verify(transport => transport.Disconnect(It.IsAny<int>(), It.IsAny<ConnectRejected>()), Times.Never);
    }

    [Fact]
    public void Receive_FloodingForSecondsInARow_KicksWithTooManyPackets()
    {
        for (var i = 0; i < 4; i++)
            _sut.Receive(PeerId, Valid(new ChatSend("Hi")));
        _time.Now = _time.Now.AddSeconds(1);

        for (var i = 0; i < 4; i++)
            _sut.Receive(PeerId, Valid(new ChatSend("Hi")));

        _transport.Verify(transport => transport.Disconnect(PeerId, It.Is<ConnectRejected>(rejected => rejected.Reason == RejectReason.TooManyPackets)), Times.Exactly(1));
    }

    [Fact]
    public void Forget_DisconnectedPeer_StartsWithFreshLimit()
    {
        for (var i = 0; i < 4; i++)
            _sut.Receive(PeerId, Valid(new ChatSend("Hi")));

        _sut.Forget(PeerId);
        _sut.Receive(PeerId, Valid(new ChatSend("Hi")));

        _handlers.Verify(handlers => handlers.TryHandle(It.IsAny<PlayerConnection>(), It.IsAny<IPacket>()), Times.Exactly(4));
    }
}
