namespace MythByte.Shared.Network.Packets;

public sealed record ChatSend(string Text) : IPacket
{
    public PacketType Type => PacketType.ChatSend;
}

public sealed record ChatMessage(int FromNetworkId, string FromName, string Text) : IPacket
{
    public PacketType Type => PacketType.ChatMessage;
}

public sealed record BattleChallenge(int TargetNetworkId) : IPacket
{
    public PacketType Type => PacketType.BattleChallenge;
}

public sealed record BattleChallenged(int ChallengeId, int FromNetworkId, string FromName) : IPacket
{
    public PacketType Type => PacketType.BattleChallenged;
}

public sealed record BattleChallengeRespond(int ChallengeId, bool Accept) : IPacket
{
    public PacketType Type => PacketType.BattleChallengeRespond;
}

public sealed record SocialEvent(SocialEventType EventType, int NetworkId, string Name) : IPacket
{
    public PacketType Type => PacketType.SocialEvent;
}
