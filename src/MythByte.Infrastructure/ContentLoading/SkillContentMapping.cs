using MythByte.Domain.Entities;

namespace MythByte.Infrastructure.ContentLoading;

public static class SkillContentMapping
{
    public const string Kind = "skill";

    public static Skill ToSkill(this SkillContent content)
    {
        var skill = new Skill
        {
            Id = ContentIds.For(Kind, content.Key!),
            Key = content.Key!,
            Name = content.Name!,
            Description = content.Description!
        };
        content.ApplyTo(skill);

        return skill;
    }

    public static void ApplyTo(this SkillContent content, Skill skill)
    {
        skill.Name = content.Name!;
        skill.Description = content.Description!;
        skill.Effect = ContentValidation.ParseEffect(content.Effect) ?? throw new ArgumentOutOfRangeException(nameof(content), content.Effect, "Unknown skill effect.");
        skill.Power = content.Power!.Value;
        skill.Priority = content.Priority;
        skill.IsBasic = content.IsBasic;
        skill.DeletedAt = null;
    }
}
