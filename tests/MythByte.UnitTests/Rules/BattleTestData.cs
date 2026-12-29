using MythByte.Rules.Battles;
using MythByte.Rules.Options;

namespace MythByte.UnitTests.Rules;

public static class BattleTestData
{
    public static readonly BattleSkill Attack = new("attack", BattleSkillEffect.Damage, 20, 0);
    public static readonly BattleSkill Block = new("block", BattleSkillEffect.Block, 30, 0);
    public static readonly BattleSkill Heal = new("heal", BattleSkillEffect.Heal, 10, 0);
    public static readonly BattleSkill Slow = new("slow", BattleSkillEffect.Slow, 20, 0);

    public static BattleCombatant Companion(int hp = 100, int maxHp = 100, int speed = 50, double attackMultiplier = 1)
    {
        return new BattleCombatant(hp, maxHp, speed, (decimal)attackMultiplier);
    }

    public static GameRulesOptions Options(double catchMinChance = 0.01, double catchMaxChance = 0.95, double runMinChance = 0.1, double runMaxChance = 0.95)
    {
        return new GameRulesOptions
        {
            CatchFullHpFactor = 0.33,
            CatchLevelStep = 0.02,
            CatchMinLevelFactor = 0.5,
            CatchMaxLevelFactor = 1.5,
            CatchMinChance = catchMinChance,
            CatchMaxChance = catchMaxChance,
            RunBaseChance = 0.7,
            RunMinSpeedFactor = 0.5,
            RunMaxSpeedFactor = 1.5,
            RunMinHpFactor = 0.5,
            RunMinChance = runMinChance,
            RunMaxChance = runMaxChance
        };
    }
}
