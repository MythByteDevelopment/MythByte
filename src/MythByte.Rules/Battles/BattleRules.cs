using MythByte.Rules.Options;
using MythByte.Rules.Randomness;
using MythByte.Shared.Network;

namespace MythByte.Rules.Battles;

public static class BattleRules
{
    public const int MinimumSpeed = 1;

    private const int FullPercentage = 100;

    public static BattleTurn ResolveTurn(
        BattleCombatant player,
        BattleCombatant opponent,
        BattleAction playerAction,
        BattleAction opponentAction,
        GameRulesOptions options,
        IRandomSource random)
    {
        Validate(player, nameof(player));
        Validate(opponent, nameof(opponent));

        var state = new BattleTurn(player, opponent, null, []);

        foreach (var side in ActionOrder(player, opponent, playerAction, opponentAction, random))
        {
            var (action, otherAction) = side == BattleSide.Player
                ? (playerAction, opponentAction)
                : (opponentAction, playerAction);

            state = Act(state, side, action, otherAction, options, random);

            if (state.Outcome is not null)
                break;
        }

        return state;
    }

    public static double RunChance(BattleCombatant runner, BattleCombatant other, GameRulesOptions options)
    {
        var speedFactor = Math.Clamp((double)runner.Speed / other.Speed, options.RunMinSpeedFactor, options.RunMaxSpeedFactor);
        var hpFactor = options.RunMinHpFactor + (1 - options.RunMinHpFactor) * runner.Hp / runner.MaxHp;

        return Math.Clamp(options.RunBaseChance * speedFactor * hpFactor, options.RunMinChance, options.RunMaxChance);
    }

    private static BattleSide[] ActionOrder(
        BattleCombatant player,
        BattleCombatant opponent,
        BattleAction playerAction,
        BattleAction opponentAction,
        IRandomSource random)
    {
        var comparison = ResolvesBeforeSkills(playerAction).CompareTo(ResolvesBeforeSkills(opponentAction));

        if (comparison == 0)
            comparison = Priority(playerAction).CompareTo(Priority(opponentAction));

        if (comparison == 0)
            comparison = player.Speed.CompareTo(opponent.Speed);

        if (comparison == 0)
            comparison = random.Next(0, 2) == 0 ? 1 : -1;

        return comparison > 0
            ? [BattleSide.Player, BattleSide.Opponent]
            : [BattleSide.Opponent, BattleSide.Player];
    }

    private static bool ResolvesBeforeSkills(BattleAction action) => action is not UseSkill;

    private static int Priority(BattleAction action) => action is UseSkill useSkill ? useSkill.Skill.Priority : 0;

    private static BattleTurn Act(
        BattleTurn state,
        BattleSide side,
        BattleAction action,
        BattleAction otherAction,
        GameRulesOptions options,
        IRandomSource random)
    {
        var (actor, target) = side == BattleSide.Player
            ? (state.Player, state.Opponent)
            : (state.Opponent, state.Player);

        return action switch
        {
            ThrowNet throwNet => Catch(state, side, throwNet, target, options, random),
            RunAway => Run(state, side, action, actor, target, options, random),
            UseItem useItem => Heal(state, side, action, actor, target, useItem.Healing),
            UseSkill useSkill => Skill(state, side, useSkill, actor, target, otherAction),
            _ => throw new ArgumentOutOfRangeException(nameof(action), action, "Unknown battle action.")
        };
    }

    private static BattleTurn Catch(BattleTurn state, BattleSide side, ThrowNet action, BattleCombatant target, GameRulesOptions options, IRandomSource random)
    {
        var caught = CatchRules.TryCatch(target, action.Target, action.NetStrength, options, random);

        return Record(state, side, action, caught, 0) with { Outcome = caught ? BattleOutcome.Caught : null };
    }

    private static BattleTurn Run(BattleTurn state, BattleSide side, BattleAction action, BattleCombatant actor, BattleCombatant target, GameRulesOptions options, IRandomSource random)
    {
        var escaped = random.NextDouble() < RunChance(actor, target, options);
        var outcome = side == BattleSide.Player ? BattleOutcome.Fled : BattleOutcome.OpponentFled;

        return Record(state, side, action, escaped, 0) with { Outcome = escaped ? outcome : null };
    }

    private static BattleTurn Skill(BattleTurn state, BattleSide side, UseSkill action, BattleCombatant actor, BattleCombatant target, BattleAction otherAction)
    {
        var skill = action.Skill;

        return skill.Effect switch
        {
            BattleSkillEffect.Damage => Attack(state, side, action, actor, target, otherAction),
            BattleSkillEffect.Block => Record(state, side, action, true, 0),
            BattleSkillEffect.Heal => Heal(state, side, action, actor, target, AtLeastOne((decimal)actor.MaxHp * skill.Power / FullPercentage)),
            BattleSkillEffect.Slow => Slow(state, side, action, actor, target),
            _ => throw new ArgumentOutOfRangeException(nameof(action), skill.Effect, "Unknown skill effect.")
        };
    }

    private static BattleTurn Attack(BattleTurn state, BattleSide side, UseSkill action, BattleCombatant actor, BattleCombatant target, BattleAction otherAction)
    {
        var damageTaken = DamageTakenPercentage(otherAction);
        var damage = damageTaken == 0
            ? 0
            : AtLeastOne(action.Skill.Power * actor.AttackMultiplier * damageTaken / FullPercentage);
        var hit = target with { Hp = Math.Max(0, target.Hp - damage) };
        var amount = target.Hp - hit.Hp;

        state = Record(Update(state, side, actor, hit), side, action, amount > 0, amount);

        if (!hit.IsFainted)
            return state;

        return state with { Outcome = side == BattleSide.Player ? BattleOutcome.Won : BattleOutcome.Lost };
    }

    private static BattleTurn Heal(BattleTurn state, BattleSide side, BattleAction action, BattleCombatant actor, BattleCombatant target, int healing)
    {
        var amount = Math.Clamp(healing, 0, actor.MaxHp - actor.Hp);
        var healed = actor with { Hp = actor.Hp + amount };

        return Record(Update(state, side, healed, target), side, action, amount > 0, amount);
    }

    private static BattleTurn Slow(BattleTurn state, BattleSide side, UseSkill action, BattleCombatant actor, BattleCombatant target)
    {
        var slowed = target with { Speed = Math.Max(MinimumSpeed, target.Speed - action.Skill.Power) };
        var amount = target.Speed - slowed.Speed;

        return Record(Update(state, side, actor, slowed), side, action, amount > 0, amount);
    }

    private static int DamageTakenPercentage(BattleAction action)
    {
        return action is UseSkill { Skill.Effect: BattleSkillEffect.Block } block ? block.Skill.Power : FullPercentage;
    }

    private static int AtLeastOne(decimal value) => Math.Max(1, (int)Math.Round(value, MidpointRounding.AwayFromZero));

    private static BattleTurn Update(BattleTurn state, BattleSide side, BattleCombatant actor, BattleCombatant target)
    {
        return side == BattleSide.Player
            ? state with { Player = actor, Opponent = target }
            : state with { Player = target, Opponent = actor };
    }

    private static BattleTurn Record(BattleTurn state, BattleSide side, BattleAction action, bool succeeded, int amount)
    {
        return state with { Events = [.. state.Events, new BattleTurnEvent(side, action, succeeded, amount, state.Player, state.Opponent)] };
    }

    private static void Validate(BattleCombatant combatant, string name)
    {
        if (combatant.MaxHp < 1 || combatant.Hp > combatant.MaxHp)
            throw new ArgumentException("HP must not be above the maximum HP, and the maximum must be at least 1.", name);

        if (combatant.IsFainted)
            throw new ArgumentException("A fainted combatant cannot take a turn.", name);

        if (combatant.Speed < MinimumSpeed)
            throw new ArgumentException($"Speed must be at least {MinimumSpeed}.", name);
    }
}
