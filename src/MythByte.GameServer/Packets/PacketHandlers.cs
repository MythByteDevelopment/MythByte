using MythByte.GameServer.Connections;
using MythByte.Shared.Network;

namespace MythByte.GameServer.Packets;

public class PacketHandlers : IPacketHandlers
{
    private readonly Dictionary<Type, Action<PlayerConnection, IPacket>> _handlers = [];

    public void On<TPacket>(Action<PlayerConnection, TPacket> handler) where TPacket : IPacket
    {
        if (!_handlers.TryAdd(typeof(TPacket), (connection, packet) => handler(connection, (TPacket)packet)))
            throw new ArgumentException($"{typeof(TPacket).Name} already has a handler.", nameof(handler));
    }

    public bool TryHandle(PlayerConnection connection, IPacket packet)
    {
        if (!_handlers.TryGetValue(packet.GetType(), out var handler))
            return false;

        packet.Validate();
        handler(connection, packet);
        return true;
    }
}
