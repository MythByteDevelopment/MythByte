namespace MythByte.Shared.Network.Packets;

public sealed record ChunkData(ushort MapId, int ChunkX, int ChunkY, string MapHash) : IPacket
{
    public PacketType Type => PacketType.ChunkData;
}

public sealed record WorldSnapshot(uint Tick, IReadOnlyList<EntityState> Entities) : IPacket
{
    public PacketType Type => PacketType.WorldSnapshot;
}
