using MythByte.Rules.Battles;
using MythByte.Shared.Network;
using static MythByte.UnitTests.Rules.BattleTestData;

namespace MythByte.UnitTests.Rules;

public class BattleRulesTests
{
    private static readonly ThrowNet Net = new(new CatchTarget(0.45, 5), 1);

    [Theory]
    [InlineData(1, 80)]
    [InlineData(1.5, 70)]
    [InlineData(0.01, 99)]
    public void ResolveTurn_Attack_DealsPowerTimesMultiplier(double multiplier, int expectedHp)
    {
        var turn = Resolve(Critter(attackMultiplier: multiplier), Critter(speed: 10), new UseSkill(Attack), new UseSkill(Slow));

        Assert.Equal(expectedHp, turn.Opponent.Hp);
        Assert.Equal(100 - expectedHp, turn.Events[0].Amount);
        Assert.Null(turn.Outcome);
    }

    [Fact]
    public void ResolveTurn_DamageOfExactlyAHalf_RoundsUp()
    {
        var turn = Resolve(Critter(attackMultiplier: 1.75), Critter(), new UseSkill(Attack), new UseSkill(Block));

        Assert.Equal(89, turn.Opponent.Hp);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(90)]
    public void ResolveTurn_Block_ProtectsTheWholeTurn(int blockerSpeed)
    {
        var turn = Resolve(Critter(), Critter(speed: blockerSpeed), new UseSkill(Attack), new UseSkill(Block));

        Assert.Equal(94, turn.Opponent.Hp);
    }

    [Fact]
    public void ResolveTurn_BlockThatTakesNothing_PreventsAllDamage()
    {
        var turn = Resolve(Critter(), Critter(), new UseSkill(Attack), new UseSkill(Block with { Power = 0 }));

        Assert.Equal(100, turn.Opponent.Hp);
        Assert.False(turn.Events.Single(e => e.Actor == BattleSide.Player).Succeeded);
    }

    [Theory]
    [InlineData(50, 100, 60)]
    [InlineData(95, 100, 100)]
    [InlineData(1, 4, 2)]
    public void ResolveTurn_Heal_RestoresPartOfMaxHp(int hp, int maxHp, int expectedHp)
    {
        var turn = Resolve(Critter(hp, maxHp), Critter(), new UseSkill(Heal), new UseSkill(Block));

        Assert.Equal(expectedHp, turn.Player.Hp);
    }

    [Fact]
    public void ResolveTurn_HealAtFullHp_HasNoEffect()
    {
        var turn = Resolve(Critter(), Critter(speed: 10), new UseSkill(Heal), new UseSkill(Block));

        Assert.Equal(100, turn.Player.Hp);
        Assert.False(turn.Events[0].Succeeded);
        Assert.Equal(0, turn.Events[0].Amount);
    }

    [Theory]
    [InlineData(50, 30)]
    [InlineData(21, 1)]
    [InlineData(15, 1)]
    public void ResolveTurn_Slow_LowersSpeedToAtLeastOne(int speed, int expectedSpeed)
    {
        var turn = Resolve(Critter(), Critter(speed: speed), new UseSkill(Slow), new UseSkill(Block));

        Assert.Equal(expectedSpeed, turn.Opponent.Speed);
    }

    [Fact]
    public void ResolveTurn_SlowAtSpeedOne_HasNoEffect()
    {
        var turn = Resolve(Critter(), Critter(speed: 1), new UseSkill(Slow), new UseSkill(Block));

        Assert.Equal(1, turn.Opponent.Speed);
        Assert.False(turn.Events[0].Succeeded);
    }

    [Theory]
    [InlineData(60, 50, BattleSide.Player)]
    [InlineData(50, 60, BattleSide.Opponent)]
    public void ResolveTurn_SamePriority_FasterActsFirst(int playerSpeed, int opponentSpeed, BattleSide expected)
    {
        var random = new FixedRandomSource();

        var turn = Resolve(Critter(speed: playerSpeed), Critter(speed: opponentSpeed), new UseSkill(Attack), new UseSkill(Attack), random);

        Assert.Equal(expected, turn.Events[0].Actor);
        Assert.Equal(0, random.NextCalls);
    }

    [Fact]
    public void ResolveTurn_HigherPriority_ActsBeforeFaster()
    {
        var turn = Resolve(Critter(speed: 1), Critter(speed: 99), new UseSkill(Attack with { Priority = 1 }), new UseSkill(Attack));

        Assert.Equal(BattleSide.Player, turn.Events[0].Actor);
    }

    [Theory]
    [InlineData(0, BattleSide.Player)]
    [InlineData(1, BattleSide.Opponent)]
    public void ResolveTurn_SpeedTie_IsDecidedByTheRandomSource(int roll, BattleSide expected)
    {
        var random = new FixedRandomSource(next: roll);

        var turn = Resolve(Critter(), Critter(), new UseSkill(Attack), new UseSkill(Attack), random);

        Assert.Equal(expected, turn.Events[0].Actor);
        Assert.Equal(1, random.NextCalls);
    }

    [Fact]
    public void ResolveTurn_HpExactlyZero_WinsAndSkipsTheOtherAction()
    {
        var turn = Resolve(Critter(speed: 60), Critter(20), new UseSkill(Attack), new UseSkill(Attack));

        Assert.Equal(0, turn.Opponent.Hp);
        Assert.Equal(100, turn.Player.Hp);
        Assert.Equal(BattleOutcome.Won, turn.Outcome);
        Assert.Single(turn.Events);
    }

    [Fact]
    public void ResolveTurn_OneHpLeft_ContinuesTheBattle()
    {
        var turn = Resolve(Critter(speed: 60), Critter(21), new UseSkill(Attack), new UseSkill(Attack));

        Assert.Equal(1, turn.Opponent.Hp);
        Assert.Null(turn.Outcome);
        Assert.Equal(2, turn.Events.Count);
    }

    [Fact]
    public void ResolveTurn_MoreDamageThanHp_StopsAtZero()
    {
        var turn = Resolve(Critter(5), Critter(speed: 60), new UseSkill(Attack), new UseSkill(Attack));

        Assert.Equal(0, turn.Player.Hp);
        Assert.Equal(5, turn.Events[0].Amount);
        Assert.Equal(BattleOutcome.Lost, turn.Outcome);
    }

    [Fact]
    public void ResolveTurn_Caught_EndsBeforeAFasterSkill()
    {
        var turn = Resolve(Critter(speed: 1), Critter(speed: 99), Net, new UseSkill(Attack with { Priority = 5 }), new FixedRandomSource(0));

        Assert.Equal(BattleOutcome.Caught, turn.Outcome);
        Assert.Equal(100, turn.Player.Hp);
        Assert.Single(turn.Events);
    }

    [Fact]
    public void ResolveTurn_FailedCatch_GivesTheOpponentAFreeTurn()
    {
        var turn = Resolve(Critter(), Critter(), Net, new UseSkill(Attack), new FixedRandomSource(0.99));

        Assert.Null(turn.Outcome);
        Assert.False(turn.Events[0].Succeeded);
        Assert.Equal(80, turn.Player.Hp);
    }

    [Theory]
    [InlineData(BattleSide.Player, BattleOutcome.Fled)]
    [InlineData(BattleSide.Opponent, BattleOutcome.OpponentFled)]
    public void ResolveTurn_Escaped_EndsBeforeTheSkill(BattleSide runner, BattleOutcome expected)
    {
        BattleAction run = new RunAway();
        BattleAction attack = new UseSkill(Attack);

        var turn = runner == BattleSide.Player
            ? Resolve(Critter(), Critter(), run, attack, new FixedRandomSource(0))
            : Resolve(Critter(), Critter(), attack, run, new FixedRandomSource(0));

        Assert.Equal(expected, turn.Outcome);
        Assert.Single(turn.Events);
    }

    [Fact]
    public void ResolveTurn_FailedRun_GivesTheOpponentAFreeTurn()
    {
        var turn = Resolve(Critter(), Critter(), new RunAway(), new UseSkill(Attack), new FixedRandomSource(0.99));

        Assert.Null(turn.Outcome);
        Assert.Equal(80, turn.Player.Hp);
        Assert.Equal(2, turn.Events.Count);
    }

    [Fact]
    public void ResolveTurn_Item_HealsBeforeAFasterSkill()
    {
        var turn = Resolve(Critter(10, speed: 1), Critter(speed: 99), new UseItem(50), new UseSkill(Attack with { Priority = 5 }));

        Assert.Equal(BattleSide.Player, turn.Events[0].Actor);
        Assert.Equal(50, turn.Events[0].Amount);
        Assert.Equal(40, turn.Player.Hp);
        Assert.Null(turn.Outcome);
    }

    [Fact]
    public void ResolveTurn_ItemAboveMaxHp_StopsAtTheMaximum()
    {
        var turn = Resolve(Critter(90), Critter(), new UseItem(50), new UseSkill(Block));

        Assert.Equal(100, turn.Player.Hp);
        Assert.Equal(10, turn.Events[0].Amount);
    }

    [Theory]
    [InlineData(100, 50, 50, 0.7)]
    [InlineData(50, 50, 50, 0.525)]
    [InlineData(100, 60, 50, 0.84)]
    [InlineData(100, 1, 50, 0.35)]
    [InlineData(100, 500, 50, 0.95)]
    public void RunChance_HpAndSpeed_ChangeTheChance(int hp, int speed, int otherSpeed, double expected)
    {
        var chance = BattleRules.RunChance(Critter(hp, speed: speed), Critter(speed: otherSpeed), Options());

        Assert.Equal(expected, chance, 6);
    }

    [Fact]
    public void RunChance_BelowTheMinimum_IsClamped()
    {
        var chance = BattleRules.RunChance(Critter(1, speed: 1), Critter(speed: 100), Options(runMinChance: 0.3));

        Assert.Equal(0.3, chance);
    }

    [Theory]
    [InlineData(0, 100, 50)]
    [InlineData(101, 100, 50)]
    [InlineData(0, 0, 50)]
    [InlineData(100, 100, 0)]
    public void ResolveTurn_InvalidCombatant_Throws(int hp, int maxHp, int speed)
    {
        Assert.Throws<ArgumentException>(() => Resolve(Critter(hp, maxHp, speed), Critter(), new UseSkill(Attack), new UseSkill(Attack)));
    }

    private static BattleTurn Resolve(BattleCombatant player, BattleCombatant opponent, BattleAction playerAction, BattleAction opponentAction, FixedRandomSource? random = null)
    {
        return BattleRules.ResolveTurn(player, opponent, playerAction, opponentAction, Options(), random ?? new FixedRandomSource());
    }
}
