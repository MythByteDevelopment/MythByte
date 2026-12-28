using MythByte.Shared.Network;

namespace MythByte.Rules.Battles;

public sealed record BattleTurn(BattleCombatant Player, BattleCombatant Opponent, BattleOutcome? Outcome, IReadOnlyList<BattleTurnEvent> Events);
