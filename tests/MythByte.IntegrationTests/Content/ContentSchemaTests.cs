using System.Text.Json.Nodes;
using MythByte.Domain.Enums;
using MythByte.Infrastructure.ContentLoading;
using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.IntegrationTests.Content;

public class ContentSchemaTests
{
    private static readonly JsonNode Schema = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Content", "Schemas", "skills.schema.json")))!;
    private static JsonNode SkillDefinition => Schema["$defs"]!["skill"]!;

    [Fact]
    public void SkillsFile_SchemaReference_PointsToSchemaFile()
    {
        var file = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Content", ContentFiles.Skills)))!;

        var reference = file["$schema"]!.GetValue<string>();

        Assert.True(File.Exists(Path.Combine(AppContext.BaseDirectory, "Content", reference)));
    }

    [Fact]
    public void SkillSchema_Effects_MatchSkillEffectEnum()
    {
        var effects = SkillDefinition["properties"]!["effect"]!["enum"]!.AsArray().Select(e => e!.GetValue<string>());

        Assert.Equal(Enum.GetNames<SkillEffect>(), effects);
    }

    [Fact]
    public void SkillSchema_PowerRanges_MatchContentRules()
    {
        var ranges = SkillDefinition["allOf"]!.AsArray().ToDictionary(
            rule => Enum.Parse<SkillEffect>(rule!["if"]!["properties"]!["effect"]!["const"]!.GetValue<string>()),
            rule => (rule!["then"]!["properties"]!["power"]!["minimum"]!.GetValue<int>(), rule["then"]!["properties"]!["power"]!["maximum"]!.GetValue<int>()));

        Assert.Equal(ContentRules.PowerRanges.OrderBy(r => r.Key), ranges.OrderBy(r => r.Key));
    }

    [Fact]
    public void SkillSchema_Limits_MatchFieldLimits()
    {
        var properties = SkillDefinition["properties"]!;

        Assert.Equal(FieldLimits.ContentKeyMaxLength, properties["key"]!["maxLength"]!.GetValue<int>());
        Assert.Equal(FieldLimits.TextKeyMaxLength, Schema["$defs"]!["textKey"]!["maxLength"]!.GetValue<int>());
        Assert.Equal(TextKeyRules.KeyPattern().ToString(), Schema["$defs"]!["textKey"]!["pattern"]!.GetValue<string>());
        Assert.Equal(ContentRules.MinPriority, properties["priority"]!["minimum"]!.GetValue<int>());
        Assert.Equal(ContentRules.MaxPriority, properties["priority"]!["maximum"]!.GetValue<int>());
        Assert.Equal(ContentRules.KeyPattern().ToString(), properties["key"]!["pattern"]!.GetValue<string>());
    }

    [Fact]
    public void SkillSchema_SchemaVersion_MatchesSupportedVersion()
    {
        Assert.Equal(ContentFile<SkillContent>.SupportedSchemaVersion, Schema["properties"]!["schemaVersion"]!["const"]!.GetValue<int>());
    }
}
