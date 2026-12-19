namespace MythByte.Shared.Network.Packets;

public sealed record Authenticate(string Ticket) : IPacket
{
    public PacketType Type => PacketType.Authenticate;
}

public sealed record AuthenticateResult(bool Succeeded, int NetworkId, string Message) : IPacket
{
    public PacketType Type => PacketType.AuthenticateResult;
}
