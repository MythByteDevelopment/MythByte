using MythByte.Shared.Validation;
using MythByte.Shared.World;

namespace MythByte.UnitTests.Shared;

public class WorldDocumentRulesTests
{
    [Theory]
    [InlineData("town", true)]
    [InlineData("caves/mine_1-a", true)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData("Town", false)]
    [InlineData("a b", false)]
    [InlineData("../town", false)]
    [InlineData("/town", false)]
    [InlineData("town/", false)]
    [InlineData("a//b", false)]
    [InlineData("town\n", false)]
    public void NameProblem_Name_AcceptsOnlySafeNames(string? name, bool valid)
    {
        Assert.Equal(valid, WorldDocumentRules.NameProblem(name) is null);
    }

    [Fact]
    public void NameProblem_LongestName_IsAccepted()
    {
        Assert.Null(WorldDocumentRules.NameProblem(new string('a', FieldLimits.WorldDocumentNameMaxLength)));
        Assert.NotNull(WorldDocumentRules.NameProblem(new string('a', FieldLimits.WorldDocumentNameMaxLength + 1)));
    }

    [Theory]
    [InlineData(WorldDocumentType.Map, """{"type":"map","width":500,"height":1,"layers":[]}""", null)]
    [InlineData(WorldDocumentType.Map, """{"type":"map","width":501,"height":1,"layers":[]}""", "world_document.map_invalid")]
    [InlineData(WorldDocumentType.Map, """{"type":"map","width":0,"height":1,"layers":[]}""", "world_document.map_invalid")]
    [InlineData(WorldDocumentType.Map, """{"type":"map","width":"5","height":1,"layers":[]}""", "world_document.map_invalid")]
    [InlineData(WorldDocumentType.Map, """{"type":"map","width":5,"height":1}""", "world_document.map_invalid")]
    [InlineData(WorldDocumentType.Map, """{"type":5}""", "world_document.map_invalid")]
    [InlineData(WorldDocumentType.Quest, """{"title":"Find the cat"}""", null)]
    [InlineData(WorldDocumentType.Dialog, "[]", "world_document.content_invalid")]
    [InlineData(WorldDocumentType.Dialog, "{", "world_document.content_invalid")]
    [InlineData(WorldDocumentType.Dialog, "", "world_document.content_invalid")]
    public void ContentProblem_Content_ReturnsExpectedKey(WorldDocumentType type, string content, string? key)
    {
        Assert.Equal(key, WorldDocumentRules.ContentProblem(type, content)?.Key);
    }

    [Fact]
    public void ContentProblem_TooLong_ReturnsContentSize()
    {
        Assert.Equal(WorldDocumentMessages.ContentSize, WorldDocumentRules.ContentProblem(WorldDocumentType.Quest, new string(' ', FieldLimits.WorldDocumentContentMaxLength) + "{}"));
    }
}
