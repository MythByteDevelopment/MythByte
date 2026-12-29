namespace MythByte.Shared.Network.Packets;

public sealed record TeamList(IReadOnlyList<TeamMember> Members) : IPacket
{
    public PacketType Type => PacketType.TeamList;
}

public sealed record EquipCompanion(byte Slot) : IPacket
{
    public PacketType Type => PacketType.EquipCompanion;
}

public sealed record ReorderTeam(byte FromSlot, byte ToSlot) : IPacket
{
    public PacketType Type => PacketType.ReorderTeam;
}

public sealed record RenameCompanion(byte Slot, string Nickname) : IPacket
{
    public PacketType Type => PacketType.RenameCompanion;
}
