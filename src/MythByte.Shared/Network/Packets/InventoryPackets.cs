namespace MythByte.Shared.Network.Packets;

public sealed record BagChanged(IReadOnlyList<BagItem> Items) : IPacket
{
    public PacketType Type => PacketType.BagChanged;
}

public sealed record UseItem(ushort ItemId, byte? TargetSlot) : IPacket
{
    public PacketType Type => PacketType.UseItem;
}
