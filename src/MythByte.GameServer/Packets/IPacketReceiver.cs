using MythByte.Networking.Packets;

namespace MythByte.GameServer.Packets;

public interface IPacketReceiver
{
    void Receive(int peerId, PacketReadResult result);
    void Forget(int peerId);
}
