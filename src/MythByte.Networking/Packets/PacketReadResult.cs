using MythByte.Shared.Network;

namespace MythByte.Networking.Packets;

public sealed record PacketReadResult(IPacket? Packet, PacketError Error, int Size)
{
    public bool Succeeded => Packet is not null;

    public static PacketReadResult Ok(IPacket packet, int size) => new(packet, PacketError.None, size);

    public static PacketReadResult Fail(PacketError error, int size) => new(null, error, size);
}
