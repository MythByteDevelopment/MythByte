namespace MythByte.Shared.Network.Packets;

public sealed record BattleStarted(int BattleId, bool IsWild, int OpponentNetworkId, BattleCompanion Player, BattleCompanion Opponent) : IPacket
{
    public PacketType Type => PacketType.BattleStarted;
}

public sealed record ChooseBattleAction(int BattleId, ushort Turn, BattleActionType Action, byte Argument) : IPacket
{
    public PacketType Type => PacketType.ChooseBattleAction;
}

public sealed record BattleTurnResult(int BattleId, ushort Turn, IReadOnlyList<BattleEvent> Events) : IPacket
{
    public PacketType Type => PacketType.BattleTurnResult;
}

public sealed record BattleEnded(int BattleId, BattleOutcome Outcome, int ExperienceGained) : IPacket
{
    public PacketType Type => PacketType.BattleEnded;
}
