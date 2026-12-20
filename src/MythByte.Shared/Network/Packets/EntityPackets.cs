namespace MythByte.Shared.Network.Packets;

public sealed record EntitySpawned(int NetworkId, EntityKind Kind, int OwnerNetworkId, ushort ContentId, string Name, ushort MapId, int X, int Y, Direction Facing, Appearance? Appearance) : IPacket
{
    public PacketType Type => PacketType.EntitySpawned;
}

public sealed record EntityUpdated(EntityState State) : IPacket
{
    public PacketType Type => PacketType.EntityUpdated;
}

public sealed record EntityDespawned(int NetworkId) : IPacket
{
    public PacketType Type => PacketType.EntityDespawned;
}
