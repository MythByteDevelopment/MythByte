using System.Text.Json.Nodes;
using MythByte.Application.World.History;
using MythByte.Application.World.Live;
using MythByte.Shared.Localization;
using MythByte.Shared.Maps;
using MythByte.Shared.World;
using MythByte.Shared.World.Live;

namespace MythByte.UnitTests.Application;

public class LiveMapTests
{
    private const string Grass = "../Tilesets/grass.tsj";
    private const string House = "../Tilesets/house.tsj";

    private static readonly Guid Mira = Guid.NewGuid();
    private static readonly Guid Tom = Guid.NewGuid();

    private const string Content = """
        {
         "height": 2,
         "layers": [
          {
           "data": [
            1,2147483650,
            0,9
           ],
           "height": 2,
           "id": 1,
           "name": "Ground",
           "type": "tilelayer",
           "width": 2
          },
          {
           "id": 2,
           "name": "Objects",
           "objects": [
            {
             "height": 64,
             "id": 5,
             "name": "Fence",
             "polygon": [
              {
               "x": 0,
               "y": 0
              }
             ],
             "type": "sign",
             "width": 64,
             "x": 0,
             "y": 0
            }
           ],
           "type": "objectgroup"
          }
         ],
         "nextlayerid": 3,
         "nextobjectid": 6,
         "properties": [
          {
           "name": "spawnX",
           "type": "int",
           "value": 1
          },
          {
           "name": "tileCount:grass",
           "type": "int",
           "value": 8
          },
          {
           "name": "tileCount:house",
           "type": "int",
           "value": 2
          },
          {
           "name": "tileNames:grass",
           "type": "string",
           "value": "0=grass;1=path"
          }
         ],
         "tileheight": 64,
         "tilesets": [
          {
           "firstgid": 1,
           "source": "../Tilesets/grass.tsj"
          },
          {
           "firstgid": 9,
           "source": "../Tilesets/house.tsj"
          }
         ],
         "tilewidth": 64,
         "type": "map",
         "width": 2
        }

        """;

    private readonly LiveMap _sut = LiveMap.Read(Content.ReplaceLineEndings("\n"));
    private int _sequence;

    private LiveApplied Paint(int index, int id, string? name, Guid? editor = null, string source = Grass, string tileset = "grass", int count = 8, string layer = MapLayers.Ground, bool isUndo = false, int seen = 0) =>
        _sut.Apply(new LiveBatch
        {
            Number = 1,
            SeenSequence = seen,
            Tilesets = [new LiveTileset(source, tileset, count)],
            Tiles = [new LiveTile(0, id, name, 0)],
            TileEdits = [new LiveTileEdit(layer, [index, 1, 0], isUndo)]
        }, ++_sequence, editor ?? Mira);

    private JsonNode Written() => JsonNode.Parse(_sut.Write())!;

    private uint[] Tiles(int layer = 0) => Written()["layers"]![layer]!["data"]!.AsArray().Select(t => t!.GetValue<uint>()).ToArray();

    private string? Property(string name) => Written()["properties"]!.AsArray().FirstOrDefault(p => p!["name"]!.GetValue<string>() == name)?["value"]!.ToString();

    [Fact]
    public void Write_NothingChanged_ReturnsTheSameText()
    {
        Assert.Equal(Content.ReplaceLineEndings("\n"), _sut.Write());
    }

    [Fact]
    public void Apply_KnownTile_KeepsFlipsOfOtherTilesAndUpdatesNames()
    {
        Paint(2, 3, "water");

        Assert.Equal([1u, 2147483650u, 4u, 9u], Tiles());
        Assert.Equal("0=grass;1=path;3=water", Property("tileNames:grass"));
    }

    [Fact]
    public void Apply_NameMovedInNewerTileset_UsesTheIdTheMapHasForThatName()
    {
        Paint(2, 0, "path");

        Assert.Equal(2u, Tiles()[2]);
    }

    [Fact]
    public void Apply_IdHasAnotherNameInTheMap_GetsItsOwnIdAndMakesRoom()
    {
        Paint(2, 1, "ice");

        Assert.Equal([1u, 2147483650u, 9u, 10u], Tiles());
        Assert.Equal([1, 10], Written()["tilesets"]!.AsArray().Select(t => t!["firstgid"]!.GetValue<int>()));
        Assert.Equal("0=grass;1=path;8=ice", Property("tileNames:grass"));
    }

    [Fact]
    public void Apply_NewTilesetAndLayer_AddsBoth()
    {
        Paint(0, 5, "oak", source: "../Tilesets/trees.tsj", tileset: "trees", count: 20, layer: MapLayers.Decoration);

        var layers = Written()["layers"]!.AsArray();
        Assert.Equal(["Ground", "Decoration", "Objects"], layers.Select(l => l!["name"]!.GetValue<string>()));
        Assert.Equal("20", Property("tileCount:trees"));
        var first = Written()["tilesets"]!.AsArray()[2]!["firstgid"]!.GetValue<int>();
        Assert.True(first >= 11);
        Assert.Equal((uint)first + 5, Tiles(1)[0]);
    }

    [Fact]
    public void Apply_NameNoLongerUsed_IsRemovedFromTheMap()
    {
        Paint(0, 3, "water");

        Assert.Equal("1=path;3=water", Property("tileNames:grass"));
    }

    [Fact]
    public void Apply_UndoAfterSomeoneElsesEdit_SkipsOnlyThoseTiles()
    {
        Paint(0, 2, null, Mira);
        Paint(1, 2, null, Mira);
        Paint(1, 4, null, Tom);

        var applied = _sut.Apply(new LiveBatch { Number = 2, SeenSequence = 2, TileEdits = [new LiveTileEdit(MapLayers.Ground, [0, 3, LiveTileEdit.Empty], true)] }, 4, Mira);

        Assert.Equal([0u, 5u, 0u, 9u], Tiles());
        Assert.Equal([0, 1, -1, 2, 1, -1], Assert.Single(applied.Batch.TileEdits).Runs);
    }

    [Fact]
    public void Apply_UndoAfterSeeingSomeoneElsesEdit_IsApplied()
    {
        Paint(1, 4, null, Tom);

        Paint(1, 2, null, Mira, isUndo: true, seen: 1);

        Assert.Equal(3u, Tiles()[1]);
    }

    [Fact]
    public void Apply_ObjectDeletedAndBroughtBack_KeepsWhatTheEditorDoesNotKnow()
    {
        var value = new LiveObject("sign", "Fence", 64, 0, 64, 64, new Dictionary<string, string> { ["text"] = "Hi" });

        _sut.Apply(new LiveBatch { Number = 1, ObjectEdits = [new LiveObjectEdit(5, MapLayers.Objects, null, false)] }, 1, Mira);
        Assert.Empty(Written()["layers"]![1]!["objects"]!.AsArray());
        _sut.Apply(new LiveBatch { Number = 2, ObjectEdits = [new LiveObjectEdit(5, MapLayers.Objects, value, true)] }, 2, Mira);

        var written = Assert.Single(Written()["layers"]![1]!["objects"]!.AsArray())!;
        Assert.NotNull(written["polygon"]);
        Assert.Equal((64, "Hi"), (written["x"]!.GetValue<double>(), written["properties"]![0]!["value"]!.GetValue<string>()));
    }

    [Fact]
    public void Apply_Property_ChangesOnlyThatOne()
    {
        _sut.Apply(new LiveBatch { Number = 1, PropertyEdits = [new LivePropertyEdit("spawnX", "0", false), new LivePropertyEdit("music", "town", false)] }, 1, Mira);

        Assert.Equal(("0", "town", "8"), (Property("spawnX"), Property("music"), Property("tileCount:grass")));
    }

    [Fact]
    public void Apply_TilesOverTwoRows_KeepsOldAndNewPerRow()
    {
        var history = _sut.Apply(new LiveBatch
        {
            Number = 1,
            Tilesets = [new LiveTileset(Grass, "grass", 8)],
            Tiles = [new LiveTile(0, 1, "path", 0)],
            TileEdits = [new LiveTileEdit(MapLayers.Ground, [0, 4, 0], false, 7)]
        }, 1, Mira).History;

        Assert.Equal([(0, 0, 2, 7), (0, 1, 2, 7)], history.Select(h => (h.X, h.Y, h.Length, h.Change)));
        Assert.Equal(["grass", "path"], HistoryTiles.Read(history[0].Before, 2).Select(t => t?.ToString()));
        Assert.Equal(0x80000000, HistoryTiles.Read(history[0].Before, 2)[1]!.Flip);
        Assert.Equal([null, "house 0"], HistoryTiles.Read(history[1].Before, 2).Select(t => t?.ToString()));
        Assert.All(HistoryTiles.Read(history[1].After, 2), t => Assert.Equal((Grass, "path", 0u), (t!.Source, t.Name, t.Flip)));
    }

    [Fact]
    public void Apply_SameTileAgain_IsNotAChange()
    {
        Assert.Empty(Paint(0, 0, "grass").History);
    }

    [Fact]
    public void Apply_ObjectMoved_KeepsWhereItCameFrom()
    {
        var value = new LiveObject("sign", "Fence", 64, 64, 64, 64, new Dictionary<string, string>());

        var moved = Assert.Single(_sut.Apply(new LiveBatch { Number = 1, ObjectEdits = [new LiveObjectEdit(5, MapLayers.Objects, value, false)] }, 1, Mira).History);
        var deleted = Assert.Single(_sut.Apply(new LiveBatch { Number = 2, ObjectEdits = [new LiveObjectEdit(5, MapLayers.Objects, null, false)] }, 2, Mira).History);

        Assert.Equal((5, 1, 1, 0, 0), (moved.Number, moved.X, moved.Y, moved.FromX, moved.FromY));
        Assert.Equal((moved.After, null, 1, 1), (deleted.Before, deleted.After, deleted.X, deleted.Y));
    }

    public static TheoryData<LiveBatch> InvalidBatches => new(
        new LiveBatch { Number = 0 },
        new LiveBatch { Number = 1, TileEdits = [new LiveTileEdit(MapLayers.Ground, [3, 2, LiveTileEdit.Empty], false)] },
        new LiveBatch { Number = 1, TileEdits = [new LiveTileEdit(MapLayers.Ground, [0, int.MaxValue, LiveTileEdit.Empty], false)] },
        new LiveBatch { Number = 1, TileEdits = [new LiveTileEdit(MapLayers.Ground, [0, 1, 0], false)] },
        new LiveBatch { Number = 1, TileEdits = [new LiveTileEdit("Secret", [0, 1, LiveTileEdit.Empty], false)] },
        new LiveBatch { Number = 1, Tilesets = [new LiveTileset("C:/x.tsj", "x", 1)] },
        new LiveBatch { Number = 1, Tilesets = [new LiveTileset("../Other/grass.tsj", "grass", 1)] },
        new LiveBatch { Number = 1, PropertyEdits = [new LivePropertyEdit("tileNames:grass", "0=x", false)] },
        new LiveBatch { Number = 1, ObjectEdits = [new LiveObjectEdit(1, "Other", null, false)] },
        new LiveBatch { Number = 1, NodeEdits = [new LiveNodeEdit("a", null, false)] });

    [Theory]
    [MemberData(nameof(InvalidBatches))]
    public void Apply_InvalidBatch_ThrowsAndChangesNothing(LiveBatch batch)
    {
        var exception = Assert.Throws<ArgumentException>(() => _sut.Apply(batch, 1, Mira));

        Assert.Equal(WorldDocumentMessages.EditInvalid, TextErrors.TextOf(exception));
        Assert.Equal(Content.ReplaceLineEndings("\n"), _sut.Write());
    }

    [Theory]
    [InlineData("""{"type":"map","width":2,"height":2,"layers":[{"type":"tilelayer","name":"Ground","data":[1]}]}""")]
    [InlineData("""{"type":"map","width":2,"height":2,"layers":[{"type":"tilelayer","name":"Ground","data":"eJw"}]}""")]
    [InlineData("""{"type":"map"}""")]
    public void Read_UnusableMap_ThrowsArgumentException(string content)
    {
        Assert.Throws<ArgumentException>(() => LiveMap.Read(content));
    }
}
