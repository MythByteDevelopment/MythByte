using MythByte.Rules.Options;
using MythByte.Rules.Randomness;

namespace MythByte.Rules.Battles;

public static class CatchRules
{
    public static double Chance(BattleCombatant critter, CatchTarget target, double netStrength, GameRulesOptions options)
    {
        var chance = target.CatchRate
            * netStrength
            * HpFactor(critter, options)
            * LevelFactor(target, options);

        return Math.Clamp(chance, options.CatchMinChance, options.CatchMaxChance);
    }

    public static bool TryCatch(BattleCombatant critter, CatchTarget target, double netStrength, GameRulesOptions options, IRandomSource random)
    {
        return random.NextDouble() < Chance(critter, target, netStrength, options);
    }

    private static double HpFactor(BattleCombatant critter, GameRulesOptions options)
    {
        var missingHp = 1 - (double)critter.Hp / critter.MaxHp;

        return options.CatchFullHpFactor + (1 - options.CatchFullHpFactor) * missingHp;
    }

    private static double LevelFactor(CatchTarget target, GameRulesOptions options)
    {
        if (target.PlayerLevel is null)
            return 1;

        var difference = target.PlayerLevel.Value - target.CritterLevel;

        return Math.Clamp(1 + difference * options.CatchLevelStep, options.CatchMinLevelFactor, options.CatchMaxLevelFactor);
    }
}
