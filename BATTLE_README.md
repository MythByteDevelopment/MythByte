# Battle rules

The battle maths is pure code in `src/MythByte.Rules/Battles`: plain values in, a result out, no database, network or screen. The same rules can run on the server, in the client and in the tools. Every formula below has tests in `tests/MythByte.UnitTests/Rules`.

| Class | What it does |
|---|---|
| `BattleRules.ResolveTurn` | Resolves one turn of two combatants and returns the new state, the events in order and the outcome |
| `BattleRules.RunChance` | Chance to escape |
| `CatchRules.Chance`, `TryCatch` | Chance to catch, and the roll |

Random results come from `IRandomSource`, so a test can fix them. A roll succeeds when `NextDouble()` is lower than the chance.

## Turn order

Both sides choose one action, then the turn is resolved:

1. Catch (`ThrowNet`), run (`RunAway`) and item (`UseItem`).
2. Skills (`UseSkill`), highest priority first.

Within a step the faster side goes first. With the same speed it is a 50/50 roll, again every turn.

- The turn stops as soon as a companion is caught, someone escapes or a companion reaches 0 HP. The other action is then not used.
- A failed catch or run uses up the turn, so the opponent gets a free turn. An item also costs the turn.
- The order is set at the start of the turn; Slow changes it from the next turn.
- A combatant at 0 HP cannot take a turn: `ResolveTurn` throws an `ArgumentException`.

## Skills

`power` and `priority` come from `skills.json`.

| Effect | Formula | Basic skill |
|---|---|---|
| Damage | `power × attack multiplier` | Attack, power 20 |
| Block | the blocker takes `power`% of the damage | Block, power 30 |
| Heal | `max HP × power / 100` | Heal, power 10 |
| Slow | opponent's speed `- power` for the rest of the battle | Slow, power 20 |

- Block works the whole turn, also when the attacker is faster.
- Damage and healing are rounded to whole numbers (a half goes up) and are at least 1. Only a Block with power 0 stops all damage.
- HP stays between 0 and the maximum. Speed is never lower than 1.

Examples:

| Situation | Result |
|---|---|
| Attack with multiplier 1.5 | 20 × 1.5 = 30 damage |
| The same attack against Block | 30 × 30% = 9 damage |
| Heal at 95 of 100 HP | 100 HP (5 healed) |
| Heal at 100 of 100 HP | no effect, the turn is used |
| Slow on speed 15 | speed 1 |

## Items

`UseItem` restores a fixed amount of HP, never above the maximum. Other battle items come with US35.

## Catch chance

```
chance       = catch rate × net strength × HP factor × level factor
HP factor    = CatchFullHpFactor + (1 - CatchFullHpFactor) × (1 - HP / max HP)
level factor = 1 + (player level - companion level) × CatchLevelStep
```

- The level factor stays between `CatchMinLevelFactor` and `CatchMaxLevelFactor`. Without a player level it is 1; character levels come with US69.
- The chance stays between `CatchMinChance` and `CatchMaxChance`.

Examples with catch rate 0.45, net strength 1 and no player level:

| HP of the wild companion | Chance |
|---|---|
| 100 of 100 | 0.45 × 0.33 = 14.9% |
| 50 of 100 | 0.45 × 0.665 = 29.9% |
| 1 of 100 | 0.45 × 0.9933 = 44.7% |

With a player level 10 above the companion, the chance at full HP is 14.85% × 1.2 = 17.8%.

## Run chance

```
chance       = RunBaseChance × speed factor × HP factor
speed factor = own speed / opponent's speed
HP factor    = RunMinHpFactor + (1 - RunMinHpFactor) × HP / max HP
```

- The speed factor stays between `RunMinSpeedFactor` and `RunMaxSpeedFactor`. It uses the current speed, so Slow changes the run chance.
- The chance stays between `RunMinChance` and `RunMaxChance`.

| Own HP | Speed, own and opponent | Chance |
|---|---|---|
| 100 of 100 | 50 and 50 | 70% |
| 50 of 100 | 50 and 50 | 70% × 0.75 = 52.5% |
| 100 of 100 | 60 and 50 | 70% × 1.2 = 84% |
| 100 of 100 | 1 and 50 | 70% × 0.5 = 35% |

## Settings

`GameRules` section in `src/MythByte.GameServer/appsettings.json` (`GameRulesOptions`), checked on start. Override one with an environment variable like `GameRules__RunBaseChance`.

| Setting | Default |
|---|---|
| `CatchFullHpFactor` | 0.33 |
| `CatchLevelStep` | 0.02 |
| `CatchMinLevelFactor`, `CatchMaxLevelFactor` | 0.5, 1.5 |
| `CatchMinChance`, `CatchMaxChance` | 0.01, 0.95 |
| `RunBaseChance` | 0.7 |
| `RunMinSpeedFactor`, `RunMaxSpeedFactor` | 0.5, 1.5 |
| `RunMinHpFactor` | 0.5 |
| `RunMinChance`, `RunMaxChance` | 0.1, 0.95 |
