namespace MythByte.Rules.Battles;

public abstract record BattleAction;

public sealed record UseSkill(BattleSkill Skill) : BattleAction;

public sealed record ThrowNet(CatchTarget Target, double NetStrength) : BattleAction;

public sealed record RunAway : BattleAction;

public sealed record UseItem(int Healing) : BattleAction;
