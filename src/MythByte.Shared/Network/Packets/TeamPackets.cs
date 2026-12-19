namespace MythByte.Shared.Network.Packets;

public sealed record TeamList(IReadOnlyList<TeamMember> Members) : IPacket
{
    public PacketType Type => PacketType.TeamList;
}

public sealed record EquipCritter(byte Slot) : IPacket
{
    public PacketType Type => PacketType.EquipCritter;
}

public sealed record ReorderTeam(byte FromSlot, byte ToSlot) : IPacket
{
    public PacketType Type => PacketType.ReorderTeam;
}

public sealed record RenameCritter(byte Slot, string Nickname) : IPacket
{
    public PacketType Type => PacketType.RenameCritter;
}
