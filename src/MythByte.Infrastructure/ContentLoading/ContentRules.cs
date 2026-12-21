using System.Text.RegularExpressions;
using MythByte.Domain.Enums;

namespace MythByte.Infrastructure.ContentLoading;

public static partial class ContentRules
{
    public const int MinPriority = -5;
    public const int MaxPriority = 5;

    public static readonly IReadOnlyDictionary<SkillEffect, (int Min, int Max)> PowerRanges = new Dictionary<SkillEffect, (int, int)>
    {
        [SkillEffect.Damage] = (1, 999),
        [SkillEffect.Block] = (0, 100),
        [SkillEffect.Heal] = (1, 100),
        [SkillEffect.Slow] = (1, 999)
    };

    [GeneratedRegex("^[a-z][a-z0-9_]*$")]
    public static partial Regex KeyPattern();
}
