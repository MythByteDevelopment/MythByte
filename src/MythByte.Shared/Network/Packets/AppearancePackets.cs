namespace MythByte.Shared.Network.Packets;

public sealed record EquipAccessory(AccessorySlot Slot, ushort AccessoryId) : IPacket
{
    public PacketType Type => PacketType.EquipAccessory;
}

public sealed record AppearanceChanged(int NetworkId, Appearance Appearance) : IPacket
{
    public PacketType Type => PacketType.AppearanceChanged;
}
