using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;
using MythByte.Infrastructure.ContentLoading;

namespace MythByte.Infrastructure.Seeding;

public static class SkillSeeder
{
    public static void SyncSkills(this DbContext context, IEnumerable<SkillContent> skills)
    {
        var set = context.Set<Skill>();
        var existing = set.IgnoreQueryFilters().ToDictionary(s => s.Key);

        foreach (var content in skills)
        {
            if (existing.TryGetValue(content.Key!, out var skill))
                content.ApplyTo(skill);
            else
                set.Add(content.ToSkill());
        }
    }
}
