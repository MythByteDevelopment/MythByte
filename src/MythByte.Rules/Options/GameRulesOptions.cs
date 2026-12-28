using System.ComponentModel.DataAnnotations;

namespace MythByte.Rules.Options;

public class GameRulesOptions : IValidatableObject
{
    public const string SectionName = "GameRules";

    [Range(0.0, 1.0)]
    public required double CatchFullHpFactor { get; init; }

    [Range(0.0, 1.0)]
    public required double CatchLevelStep { get; init; }

    [Range(0.0, 1.0)]
    public required double CatchMinLevelFactor { get; init; }

    [Range(1.0, 10.0)]
    public required double CatchMaxLevelFactor { get; init; }

    [Range(0.0, 1.0)]
    public required double CatchMinChance { get; init; }

    [Range(0.0, 1.0)]
    public required double CatchMaxChance { get; init; }

    [Range(0.0, 1.0)]
    public required double RunBaseChance { get; init; }

    [Range(0.0, 1.0)]
    public required double RunMinSpeedFactor { get; init; }

    [Range(1.0, 10.0)]
    public required double RunMaxSpeedFactor { get; init; }

    [Range(0.0, 1.0)]
    public required double RunMinHpFactor { get; init; }

    [Range(0.0, 1.0)]
    public required double RunMinChance { get; init; }

    [Range(0.0, 1.0)]
    public required double RunMaxChance { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CatchMinChance > CatchMaxChance)
            yield return new ValidationResult($"{nameof(CatchMinChance)} must not be higher than {nameof(CatchMaxChance)}.", [nameof(CatchMinChance)]);

        if (RunMinChance > RunMaxChance)
            yield return new ValidationResult($"{nameof(RunMinChance)} must not be higher than {nameof(RunMaxChance)}.", [nameof(RunMinChance)]);
    }
}
