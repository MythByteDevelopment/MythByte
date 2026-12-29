using MythByte.Rules.Battles;
using static MythByte.UnitTests.Rules.BattleTestData;

namespace MythByte.UnitTests.Rules;

public class CatchRulesTests
{
    [Theory]
    [InlineData(100, 0.1485)]
    [InlineData(50, 0.29925)]
    [InlineData(1, 0.446985)]
    public void Chance_LowerHp_IsHigher(int hp, double expected)
    {
        var chance = CatchRules.Chance(Companion(hp), new CatchTarget(0.45, 5), 1, Options());

        Assert.Equal(expected, chance, 6);
    }

    [Theory]
    [InlineData(5, 0.1485)]
    [InlineData(15, 0.1782)]
    [InlineData(1, 0.13662)]
    [InlineData(100, 0.22275)]
    public void Chance_PlayerLevel_ScalesWithTheDifference(int playerLevel, double expected)
    {
        var chance = CatchRules.Chance(Companion(), new CatchTarget(0.45, 5, playerLevel), 1, Options());

        Assert.Equal(expected, chance, 6);
    }

    [Fact]
    public void Chance_CompanionFarAbovePlayer_StopsAtMinimumLevelFactor()
    {
        var chance = CatchRules.Chance(Companion(), new CatchTarget(0.45, 90, 1), 1, Options());

        Assert.Equal(0.07425, chance, 6);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(100)]
    public void Chance_NoPlayerLevel_IgnoresCompanionLevel(int companionLevel)
    {
        var chance = CatchRules.Chance(Companion(), new CatchTarget(0.45, companionLevel), 1, Options());

        Assert.Equal(0.1485, chance, 6);
    }

    [Theory]
    [InlineData(0.45, 2, 0.297)]
    [InlineData(0.9, 1, 0.297)]
    public void Chance_BetterNetOrCatchRate_IsHigher(double catchRate, double netStrength, double expected)
    {
        var chance = CatchRules.Chance(Companion(), new CatchTarget(catchRate, 5), netStrength, Options());

        Assert.Equal(expected, chance, 6);
    }

    [Theory]
    [InlineData(0, 0.01)]
    [InlineData(100, 0.95)]
    public void Chance_OutsideTheLimits_IsClamped(double netStrength, double expected)
    {
        var chance = CatchRules.Chance(Companion(), new CatchTarget(0.45, 5), netStrength, Options());

        Assert.Equal(expected, chance);
    }

    [Theory]
    [InlineData(0.94, true)]
    [InlineData(0.95, false)]
    public void TryCatch_Roll_MustBeBelowTheChance(double roll, bool expected)
    {
        var caught = CatchRules.TryCatch(Companion(), new CatchTarget(0.45, 5), 100, Options(), new FixedRandomSource(roll));

        Assert.Equal(expected, caught);
    }
}
