using MythByte.Rules.Options;
using MythByte.Rules.Randomness;

namespace MythByte.Rules.Battles;

public static class CatchRules
{
    public static double Chance(BattleCombatant companion, CatchTarget target, double netStrength, GameRulesOptions options)
    {
        var chance = target.CatchRate
            * netStrength
            * HpFactor(companion, options)
            * LevelFactor(target, options);

        return Math.Clamp(chance, options.CatchMinChance, options.CatchMaxChance);
    }

    public static bool TryCatch(BattleCombatant companion, CatchTarget target, double netStrength, GameRulesOptions options, IRandomSource random)
    {
        return random.NextDouble() < Chance(companion, target, netStrength, options);
    }

    private static double HpFactor(BattleCombatant companion, GameRulesOptions options)
    {
        var missingHp = 1 - (double)companion.Hp / companion.MaxHp;

        return options.CatchFullHpFactor + (1 - options.CatchFullHpFactor) * missingHp;
    }

    private static double LevelFactor(CatchTarget target, GameRulesOptions options)
    {
        if (target.PlayerLevel is null)
            return 1;

        var difference = target.PlayerLevel.Value - target.CompanionLevel;

        return Math.Clamp(1 + difference * options.CatchLevelStep, options.CatchMinLevelFactor, options.CatchMaxLevelFactor);
    }
}
