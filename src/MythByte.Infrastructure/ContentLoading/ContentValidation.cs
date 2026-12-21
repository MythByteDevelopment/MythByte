using MythByte.Domain.Enums;
using MythByte.Shared.Validation;

namespace MythByte.Infrastructure.ContentLoading;

public static class ContentValidation
{
    public static IEnumerable<string> Validate(this SkillContent skill, string location)
    {
        foreach (var error in ValidateKey(skill.Key))
            yield return $"{location}: {error}";
        foreach (var error in ValidateText("name", skill.Name, FieldLimits.ContentNameMaxLength))
            yield return $"{location}: {error}";
        foreach (var error in ValidateText("description", skill.Description, FieldLimits.ContentDescriptionMaxLength))
            yield return $"{location}: {error}";

        var effect = ParseEffect(skill.Effect);
        if (string.IsNullOrWhiteSpace(skill.Effect))
            yield return $"{location}: effect is required ({string.Join(", ", Enum.GetNames<SkillEffect>())}).";
        else if (effect is null)
            yield return $"{location}: effect '{skill.Effect}' is unknown, use one of {string.Join(", ", Enum.GetNames<SkillEffect>())}.";

        if (skill.Power is null)
            yield return $"{location}: power is required.";
        else if (effect is not null)
        {
            var (min, max) = ContentRules.PowerRanges[effect.Value];
            if (skill.Power < min || skill.Power > max)
                yield return $"{location}: power {skill.Power} must be between {min} and {max} for effect {effect}.";
        }

        if (skill.Priority < ContentRules.MinPriority || skill.Priority > ContentRules.MaxPriority)
            yield return $"{location}: priority {skill.Priority} must be between {ContentRules.MinPriority} and {ContentRules.MaxPriority}.";
    }

    public static SkillEffect? ParseEffect(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        return Enum.GetNames<SkillEffect>().Contains(value) ? Enum.Parse<SkillEffect>(value) : null;
    }

    private static IEnumerable<string> ValidateKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            yield return "key is required.";
        else if (key.Length > FieldLimits.ContentKeyMaxLength)
            yield return $"key is longer than {FieldLimits.ContentKeyMaxLength} characters.";
        else if (!ContentRules.KeyPattern().IsMatch(key))
            yield return $"key '{key}' may only contain lower case letters, digits and _, and must start with a letter.";
    }

    private static IEnumerable<string> ValidateText(string field, string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            yield return $"{field} is required.";
        else if (value.Length > maxLength)
            yield return $"{field} is longer than {maxLength} characters.";
    }
}
