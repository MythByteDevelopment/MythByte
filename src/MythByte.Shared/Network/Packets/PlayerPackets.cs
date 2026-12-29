namespace MythByte.Shared.Network.Packets;

public sealed record PlayerInput(uint Sequence, Direction Direction) : IPacket
{
    public PacketType Type => PacketType.PlayerInput;
}

public sealed record PlayerMoved(uint LastInputSequence, int X, int Y, Direction Facing) : IPacket
{
    public PacketType Type => PacketType.PlayerMoved;
}

public sealed record PlayerState(int NetworkId, string Name, ushort MapId, int X, int Y, Direction Facing, Appearance Appearance) : IPacket
{
    public PacketType Type => PacketType.PlayerState;
}

public sealed record EquippedCompanionChanged(int NetworkId, ushort SpeciesId) : IPacket
{
    public PacketType Type => PacketType.EquippedCompanionChanged;
}
