using MythByte.Domain.Enums;

namespace MythByte.Domain.Entities;

public class Skill : Entity
{
    public required string Key { get; set; }
    public required string NameKey { get; set; }
    public required string DescriptionKey { get; set; }
    public SkillEffect Effect { get; set; }
    public int Power { get; set; }
    public int Priority { get; set; }
    public bool IsBasic { get; set; }
}
