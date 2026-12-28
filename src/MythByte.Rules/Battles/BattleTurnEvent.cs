using MythByte.Shared.Network;

namespace MythByte.Rules.Battles;

public sealed record BattleTurnEvent(BattleSide Actor, BattleAction Action, bool Succeeded, int Amount, BattleCombatant Player, BattleCombatant Opponent);
