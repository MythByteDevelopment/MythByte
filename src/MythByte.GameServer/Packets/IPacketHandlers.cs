using MythByte.GameServer.Connections;
using MythByte.Shared.Network;

namespace MythByte.GameServer.Packets;

public interface IPacketHandlers
{
    void On<TPacket>(Action<PlayerConnection, TPacket> handler) where TPacket : IPacket;
    bool TryHandle(PlayerConnection connection, IPacket packet);
}
