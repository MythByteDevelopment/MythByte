using MythByte.Domain.Enums;
using MythByte.Infrastructure.ContentLoading;

namespace MythByte.IntegrationTests.Content;

public class ContentValidationTests
{
    private const string Location = "skills.json items[0]";

    [Fact]
    public void Validate_ValidSkill_ReturnsNoErrors()
    {
        var errors = Skill().Validate(Location);

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(null, "key is required.")]
    [InlineData("", "key is required.")]
    [InlineData("Attack", "key 'Attack' may only contain lower case letters, digits and _, and must start with a letter.")]
    [InlineData("1st", "key '1st' may only contain lower case letters, digits and _, and must start with a letter.")]
    [InlineData("fire-ball", "key 'fire-ball' may only contain lower case letters, digits and _, and must start with a letter.")]
    public void Validate_InvalidKey_ReturnsError(string? key, string expected)
    {
        var errors = Skill(key: key).Validate(Location);

        Assert.Equal([$"{Location}: {expected}"], errors);
    }

    [Fact]
    public void Validate_KeyAtMaxLength_ReturnsNoErrors()
    {
        var errors = Skill(key: new string('a', 50)).Validate(Location);

        Assert.Empty(errors);
    }

    [Fact]
    public void Validate_KeyTooLong_ReturnsError()
    {
        var errors = Skill(key: new string('a', 51)).Validate(Location);

        Assert.Equal([$"{Location}: key is longer than 50 characters."], errors);
    }

    [Fact]
    public void Validate_MissingNameAndDescription_ReturnsBothErrors()
    {
        var errors = Skill(name: " ", description: null).Validate(Location);

        Assert.Equal([$"{Location}: name is required.", $"{Location}: description is required."], errors);
    }

    [Fact]
    public void Validate_DescriptionTooLong_ReturnsError()
    {
        var errors = Skill(description: new string('x', 201)).Validate(Location);

        Assert.Equal([$"{Location}: description is longer than 200 characters."], errors);
    }

    [Theory]
    [InlineData("damage")]
    [InlineData("Fire")]
    [InlineData("1")]
    public void Validate_UnknownEffect_ReturnsErrorWithOptions(string effect)
    {
        var errors = Skill(effect: effect).Validate(Location);

        Assert.Equal([$"{Location}: effect '{effect}' is unknown, use one of Damage, Block, Heal, Slow."], errors);
    }

    [Fact]
    public void Validate_MissingEffect_ReturnsError()
    {
        var errors = Skill(effect: null).Validate(Location);

        Assert.Equal([$"{Location}: effect is required (Damage, Block, Heal, Slow)."], errors);
    }

    [Fact]
    public void Validate_MissingPower_ReturnsError()
    {
        var errors = new SkillContent { Key = "attack", Name = "Attack", Description = "Hits.", Effect = "Damage" }.Validate(Location);

        Assert.Equal([$"{Location}: power is required."], errors);
    }

    [Theory]
    [InlineData("Damage", 1)]
    [InlineData("Damage", 999)]
    [InlineData("Block", 0)]
    [InlineData("Block", 100)]
    [InlineData("Heal", 1)]
    [InlineData("Heal", 100)]
    [InlineData("Slow", 1)]
    [InlineData("Slow", 999)]
    public void Validate_PowerAtBoundary_ReturnsNoErrors(string effect, int power)
    {
        var errors = Skill(effect: effect, power: power).Validate(Location);

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData("Damage", 0, 1, 999)]
    [InlineData("Damage", 1000, 1, 999)]
    [InlineData("Block", -1, 0, 100)]
    [InlineData("Block", 101, 0, 100)]
    [InlineData("Heal", 0, 1, 100)]
    [InlineData("Heal", 101, 1, 100)]
    [InlineData("Slow", 0, 1, 999)]
    public void Validate_PowerOutOfRange_ReturnsError(string effect, int power, int min, int max)
    {
        var errors = Skill(effect: effect, power: power).Validate(Location);

        Assert.Equal([$"{Location}: power {power} must be between {min} and {max} for effect {effect}."], errors);
    }

    [Theory]
    [InlineData(-6)]
    [InlineData(6)]
    public void Validate_PriorityOutOfRange_ReturnsError(int priority)
    {
        var errors = Skill(priority: priority).Validate(Location);

        Assert.Equal([$"{Location}: priority {priority} must be between -5 and 5."], errors);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(5)]
    public void Validate_PriorityAtBoundary_ReturnsNoErrors(int priority)
    {
        var errors = Skill(priority: priority).Validate(Location);

        Assert.Empty(errors);
    }

    [Fact]
    public void ParseEffect_EveryEnumName_ParsesToEnum()
    {
        var parsed = Enum.GetNames<SkillEffect>().Select(ContentValidation.ParseEffect);

        Assert.Equal(Enum.GetValues<SkillEffect>().Cast<SkillEffect?>(), parsed);
    }

    [Fact]
    public void PowerRanges_EveryEffect_HasRange()
    {
        Assert.Equal(Enum.GetValues<SkillEffect>(), ContentRules.PowerRanges.Keys.Order());
    }

    private static SkillContent Skill(string? key = "attack", string? name = "Attack", string? description = "Hits.", string? effect = "Damage", int power = 20, int priority = 0) => new()
    {
        Key = key,
        Name = name,
        Description = description,
        Effect = effect,
        Power = power,
        Priority = priority,
        IsBasic = true
    };
}
