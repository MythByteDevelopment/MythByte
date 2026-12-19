using MythByte.GameServer.Connections;
using MythByte.GameServer.Packets;
using MythByte.Shared.Network.Packets;

namespace MythByte.UnitTests.GameServer;

public class PacketHandlersTests
{
    private static readonly PlayerConnection Connection = new(10, 1, "1.0.0", DateTime.UtcNow);

    private readonly PacketHandlers _sut = new();

    [Fact]
    public void TryHandle_RegisteredValidPacket_CallsHandler()
    {
        ChatSend? handled = null;
        _sut.On<ChatSend>((_, packet) => handled = packet);

        var result = _sut.TryHandle(Connection, new ChatSend("Hi"));

        Assert.True(result);
        Assert.Equal(new ChatSend("Hi"), handled);
    }

    [Fact]
    public void TryHandle_InvalidPacket_ThrowsBeforeHandler()
    {
        var called = false;
        _sut.On<ChatSend>((_, _) => called = true);

        Assert.Throws<ArgumentException>(() => _sut.TryHandle(Connection, new ChatSend(" ")));
        Assert.False(called);
    }

    [Fact]
    public void TryHandle_NoHandler_ReturnsFalse()
    {
        var result = _sut.TryHandle(Connection, new ChatSend("Hi"));

        Assert.False(result);
    }

    [Fact]
    public void On_SecondHandlerForSamePacket_ThrowsArgumentException()
    {
        _sut.On<ChatSend>((_, _) => { });

        Assert.Throws<ArgumentException>(() => _sut.On<ChatSend>((_, _) => { }));
    }
}
