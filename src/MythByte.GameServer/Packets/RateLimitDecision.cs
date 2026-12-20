namespace MythByte.GameServer.Packets;

public enum RateLimitDecision
{
    Allowed,
    Dropped,
    Throttled,
    Kick
}
