namespace MythByte.Shared.Network.Packets;

public sealed record InteractNpc(int NetworkId) : IPacket
{
    public PacketType Type => PacketType.InteractNpc;
}

public sealed record InteractObject(int X, int Y) : IPacket
{
    public PacketType Type => PacketType.InteractObject;
}

public sealed record DialogueShown(string Speaker, string Text) : IPacket
{
    public PacketType Type => PacketType.DialogueShown;
}
