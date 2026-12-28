namespace MythByte.Rules.Battles;

public sealed record BattleCombatant(int Hp, int MaxHp, int Speed, decimal AttackMultiplier)
{
    public bool IsFainted => Hp <= 0;
}
