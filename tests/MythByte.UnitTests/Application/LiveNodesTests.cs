using System.Text.Json;
using System.Text.Json.Nodes;
using MythByte.Application.World.Live;
using MythByte.Shared.World.Live;

namespace MythByte.UnitTests.Application;

public class LiveNodesTests
{
    private static readonly Guid Mira = Guid.NewGuid();
    private static readonly Guid Tom = Guid.NewGuid();

    private readonly LiveNodes _sut = LiveNodes.Read("""{"title":"Lost ring","nodes":{"start":{"text":"Hello"}}}""");

    private static JsonElement Json(string value) => JsonDocument.Parse(value).RootElement;

    private JsonNode Written() => JsonNode.Parse(_sut.Write())!;

    [Fact]
    public void Apply_TwoPeopleSameNode_LastEditWins()
    {
        _sut.Apply(new LiveBatch { Number = 1, NodeEdits = [new LiveNodeEdit("start", Json("""{"text":"Hi"}"""), false)] }, 1, Mira);
        _sut.Apply(new LiveBatch { Number = 1, NodeEdits = [new LiveNodeEdit("start", Json("""{"text":"Hey"}"""), false), new LiveNodeEdit("end", Json("{}"), false)] }, 2, Tom);

        Assert.Equal("Hey", Written()["nodes"]!["start"]!["text"]!.GetValue<string>());
        Assert.NotNull(Written()["nodes"]!["end"]);
    }

    [Fact]
    public void Apply_UndoAfterSomeoneElsesEdit_IsSkipped()
    {
        _sut.Apply(new LiveBatch { Number = 1, NodeEdits = [new LiveNodeEdit("start", Json("""{"text":"Hey"}"""), false)] }, 1, Tom);

        var applied = _sut.Apply(new LiveBatch { Number = 1, SeenSequence = 0, NodeEdits = [new LiveNodeEdit("start", null, true)] }, 2, Mira);

        Assert.Empty(applied.Batch.NodeEdits);
        Assert.NotNull(Written()["nodes"]!["start"]);
    }

    [Fact]
    public void Apply_FieldAndRemovedNode_ChangesTheDocument()
    {
        _sut.Apply(new LiveBatch { Number = 1, FieldEdits = [new LiveFieldEdit("title", Json("\"Found ring\""), false)], NodeEdits = [new LiveNodeEdit("start", null, false)] }, 1, Mira);

        Assert.Equal("Found ring", Written()["title"]!.GetValue<string>());
        Assert.Empty(Written()["nodes"]!.AsObject());
    }

    [Fact]
    public void Apply_NodesAsField_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => _sut.Apply(new LiveBatch { Number = 1, FieldEdits = [new LiveFieldEdit("nodes", null, false)] }, 1, Mira));
    }

    [Theory]
    [InlineData("""{"nodes":[]}""")]
    [InlineData("[]")]
    [InlineData("{")]
    public void Read_NotUsable_ThrowsArgumentException(string content)
    {
        Assert.Throws<ArgumentException>(() => LiveNodes.Read(content));
    }
}
