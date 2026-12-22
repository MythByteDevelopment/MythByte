using System.Text.Json.Nodes;
using MythByte.Shared.Maps;

namespace MythByte.UnitTests.Shared;

public class TiledMapWriterTests : IDisposable
{
    private const uint FlippedHorizontally = 0x80000000;

    private readonly string _directory = Path.Combine(Path.GetTempPath(), "mythbyte-writer-" + Guid.NewGuid());

    public TiledMapWriterTests()
    {
        Directory.CreateDirectory(Path.Combine(_directory, "Maps"));
        Directory.CreateDirectory(Path.Combine(_directory, "Tilesets"));
        WriteTileset("first", 4, "grass", "path", "water", "sand");
        WriteTileset("second", 2, "house", "tree");
    }

    private string MapPath => Path.Combine(_directory, "Maps", "map.tmj");

    public void Dispose() => Directory.Delete(_directory, true);

    private void WriteTileset(string name, int count, params string[] names)
    {
        var tiles = string.Join(", ", names.Select((n, id) => $$"""{ "id": {{id}}, "properties": [{ "name": "name", "type": "string", "value": "{{n}}" }] }"""));
        File.WriteAllText(Path.Combine(_directory, "Tilesets", name + ".tsj"),
            $$"""{ "type": "tileset", "name": "{{name}}", "tilewidth": 64, "tileheight": 64, "tilecount": {{count}}, "columns": 2, "image": "{{name}}.png", "tiles": [{{tiles}}] }""");
    }

    private Tileset Tileset(string name, int firstGid) => TiledMapReader.ReadTileset(Path.Combine(_directory, "Tilesets", name + ".tsj")) with { FirstGid = firstGid };

    private TileMap CreateMap()
    {
        var layers = new List<TileLayer>
        {
            new(MapLayers.Ground, 2, 2, [1, 2, 3, 4]),
            new(MapLayers.Decoration, 2, 2, [0, 5, 0, 6]),
            new(MapLayers.Collision, 2, 2, [0, 1, 0, 0]),
            new(MapLayers.Encounter, 2, 2, [0, 0, 1, 0])
        };
        var objects = new List<MapObject>
        {
            new(1, MapObjectTypes.Door, "Inn", 64, 0, 64, 128, new Dictionary<string, string> { ["targetMap"] = "inn", ["targetX"] = "4", ["targetY"] = "7" }),
            new(2, MapObjectTypes.Sign, "", 0.5, 64, 64, 64, new Dictionary<string, string> { ["text"] = "Mind the \"well\"; é" })
        };
        var properties = new Dictionary<string, string> { [TileMap.SpawnXProperty] = "1", [TileMap.SpawnYProperty] = "0", ["title"] = "Town" };

        return new TileMap(2, 2, 64, 64, [Tileset("first", 1), Tileset("second", 5)], layers, properties, [new ObjectLayer(MapLayers.Objects, objects)]);
    }

    private JsonObject SavedJson() => JsonNode.Parse(File.ReadAllText(MapPath))!.AsObject();

    [Fact]
    public void Write_NewMap_ReadsBackEverything()
    {
        var map = CreateMap();

        TiledMapWriter.Write(map, MapPath);
        var read = TiledMapReader.Read(MapPath);

        Assert.Equal((2, 2, 64, 64), (read.Width, read.Height, read.TileWidth, read.TileHeight));
        Assert.Equal((1, 0), read.Spawn);
        Assert.Equal("Town", read.Properties["title"]);
        Assert.Equal(map.Tilesets.Select(t => (t.FirstGid, t.Name, t.SourcePath)), read.Tilesets.Select(t => (t.FirstGid, t.Name, t.SourcePath)));
        foreach (var layer in map.Layers)
            Assert.All(Enumerable.Range(0, 4), i => Assert.Equal(layer.GidAt(i % 2, i / 2), read.Layer(layer.Name)!.GidAt(i % 2, i / 2)));

        var objects = Assert.Single(read.ObjectLayers).Objects;
        Assert.Equal(2, objects.Count);
        Assert.Equal(map.ObjectLayers[0].Objects[0] with { Properties = objects[0].Properties }, objects[0]);
        Assert.Equal(map.ObjectLayers[0].Objects[1] with { Properties = objects[1].Properties }, objects[1]);
        Assert.Equal(map.ObjectLayers[0].Objects[0].Properties, objects[0].Properties);
        Assert.Equal(map.ObjectLayers[0].Objects[1].Properties, objects[1].Properties);
    }

    [Fact]
    public void Write_NewMap_UsesPlainArraysAndExternalTilesets()
    {
        TiledMapWriter.Write(CreateMap(), MapPath);

        var json = SavedJson();

        Assert.All(json["layers"]!.AsArray().Where(l => l!["type"]!.GetValue<string>() == "tilelayer"), l => Assert.IsType<JsonArray>(l!["data"]));
        Assert.Equal("../Tilesets/first.tsj", json["tilesets"]![0]!["source"]!.GetValue<string>());
        Assert.False(json["infinite"]!.GetValue<bool>());
        Assert.Equal(6, json["nextlayerid"]!.GetValue<int>());
        Assert.Equal(3, json["nextobjectid"]!.GetValue<int>());
    }

    [Fact]
    public void Write_NewMap_StoresNamesOfUsedTiles()
    {
        TiledMapWriter.Write(CreateMap(), MapPath);

        var properties = TiledMapReader.Read(MapPath).Properties;

        Assert.Equal("0=grass;1=path;2=water;3=sand", properties["tileNames:first"]);
        Assert.Equal("0=house;1=tree", properties["tileNames:second"]);
    }

    [Fact]
    public void Write_OpenedTiledMap_KeepsDataTheEditorDoesNotKnow()
    {
        File.WriteAllText(MapPath,
            $$"""
            {
             "backgroundcolor": "#102030",
             "height": 1,
             "infinite": false,
             "layers": [
              { "type": "imagelayer", "id": 1, "name": "Sky", "image": "sky.png" },
              { "type": "tilelayer", "id": 2, "name": "Ground", "opacity": 0.5, "width": 2, "height": 1, "data": [{{FlippedHorizontally | 1u}}, 2] },
              { "type": "objectgroup", "id": 3, "name": "Objects", "color": "#ff0000", "objects": [
               { "id": 7, "name": "zone", "type": "area", "x": 1.5, "y": 2, "width": 0, "height": 0, "rotation": 45, "polygon": [{ "x": 0, "y": 0 }, { "x": 10, "y": 5 }], "properties": [{ "name": "speed", "type": "float", "value": 1.50 }] }
              ] }
             ],
             "nextlayerid": 9,
             "nextobjectid": 12,
             "orientation": "orthogonal",
             "properties": [{ "name": "music", "type": "file", "value": "town.ogg" }],
             "tileheight": 64,
             "tilesets": [{ "firstgid": 1, "source": "../Tilesets/first.tsj" }],
             "tilewidth": 64,
             "type": "map",
             "width": 2
            }
            """);
        var before = SavedJson();

        TiledMapWriter.Write(TiledMapReader.ReadForEditing(MapPath).Map, MapPath);

        var after = SavedJson();
        Assert.True(JsonNode.DeepEquals(before["layers"], after["layers"]));
        Assert.True(JsonNode.DeepEquals(before["tilesets"], after["tilesets"]));
        Assert.Equal("#102030", after["backgroundcolor"]!.GetValue<string>());
        Assert.Equal((9, 12), (after["nextlayerid"]!.GetValue<int>(), after["nextobjectid"]!.GetValue<int>()));
        Assert.Contains(after["properties"]!.AsArray(), p => JsonNode.DeepEquals(p, before["properties"]![0]));
    }

    [Fact]
    public void Write_SavedTwice_GivesTheSameFile()
    {
        TiledMapWriter.Write(CreateMap(), MapPath);
        var first = File.ReadAllText(MapPath);

        TiledMapWriter.Write(TiledMapReader.ReadForEditing(MapPath).Map, MapPath);

        Assert.Equal(first, File.ReadAllText(MapPath));
        Assert.Single(Directory.GetFiles(Path.Combine(_directory, "Maps")));
    }

    [Fact]
    public void Write_WindowsLineEndings_KeepsThem()
    {
        TiledMapWriter.Write(CreateMap(), MapPath);
        File.WriteAllText(MapPath, File.ReadAllText(MapPath).Replace("\n", "\r\n"));
        var before = File.ReadAllText(MapPath);

        TiledMapWriter.Write(TiledMapReader.ReadForEditing(MapPath).Map, MapPath);

        Assert.Equal(before, File.ReadAllText(MapPath));
    }

    [Fact]
    public void ReadForEditing_DeletedTile_ListsPositionAndKeepsOtherTilesRight()
    {
        TiledMapWriter.Write(CreateMap(), MapPath);
        WriteTileset("first", 4, "path", "stone", "water", "sand");

        var result = TiledMapReader.ReadForEditing(MapPath);

        Assert.Contains(new MissingTile("first", "grass", MapLayers.Ground, 0, 0), result.MissingTiles);
        Assert.Contains(new MissingTile("first", "grass", MapLayers.Collision, 1, 0), result.MissingTiles);
        Assert.Null(result.Map.TilesetFor(result.Map.Layer(MapLayers.Ground)!.GidAt(0, 0)));
        Assert.Equal("path", NameAt(result.Map, MapLayers.Ground, 1, 0));
        Assert.Equal("house", NameAt(result.Map, MapLayers.Decoration, 1, 0));
        Assert.Equal("tree", NameAt(result.Map, MapLayers.Decoration, 1, 1));
    }

    [Fact]
    public void Write_MapWithMissingTile_RestoresTileWhenNameReturns()
    {
        TiledMapWriter.Write(CreateMap(), MapPath);
        WriteTileset("first", 4, "path", "stone", "water", "sand");
        TiledMapWriter.Write(TiledMapReader.ReadForEditing(MapPath).Map, MapPath);
        Assert.Throws<InvalidDataException>(() => TiledMapReader.Read(MapPath));
        WriteTileset("first", 5, "path", "stone", "water", "sand", "grass");

        var map = TiledMapReader.Read(MapPath);

        Assert.Equal("grass", NameAt(map, MapLayers.Ground, 0, 0));
        Assert.Equal("path", NameAt(map, MapLayers.Ground, 1, 0));
        Assert.Equal("house", NameAt(map, MapLayers.Decoration, 1, 0));
    }

    [Fact]
    public void Read_TilesetGrewIntoNextTileset_KeepsEveryTile()
    {
        TiledMapWriter.Write(CreateMap(), MapPath);
        WriteTileset("first", 6, "new_a", "new_b", "grass", "path", "water", "sand");

        var map = TiledMapReader.Read(MapPath);

        Assert.Equal(new[] { "grass", "path", "water", "sand" }, new[] { (0, 0), (1, 0), (0, 1), (1, 1) }.Select(c => NameAt(map, MapLayers.Ground, c.Item1, c.Item2)));
        Assert.Equal("house", NameAt(map, MapLayers.Decoration, 1, 0));
        Assert.Equal("tree", NameAt(map, MapLayers.Decoration, 1, 1));
    }

    [Fact]
    public void Sync_TilesetGrewIntoNextTileset_RewritesFirstGids()
    {
        TiledMapWriter.Write(CreateMap(), MapPath);
        WriteTileset("first", 6, "new_a", "new_b", "grass", "path", "water", "sand");

        var result = TileNameSync.Sync(MapPath, rewriteIds: true);

        var map = TiledMapReader.Read(MapPath);
        Assert.True(result.IdsOutdated);
        Assert.Equal(new[] { 1, 7 }, map.Tilesets.Select(t => t.FirstGid));
        Assert.Equal(7, SavedJson()["tilesets"]![1]!["firstgid"]!.GetValue<int>());
        Assert.Equal("grass", NameAt(map, MapLayers.Ground, 0, 0));
        Assert.Equal("house", NameAt(map, MapLayers.Decoration, 1, 0));
    }

    [Fact]
    public void Read_DuplicateTileNames_KeepsOriginalTile()
    {
        WriteTileset("first", 4, "grass", "grass", "water", "sand");
        TiledMapWriter.Write(CreateMap(), MapPath);

        var map = TiledMapReader.Read(MapPath);

        Assert.Equal(2, map.Layer(MapLayers.Ground)!.GidAt(1, 0));
    }

    [Fact]
    public void ReadForEditing_GroupLayer_ThrowsInvalidDataException()
    {
        TiledMapWriter.Write(CreateMap(), MapPath);
        var json = SavedJson();
        json["layers"]!.AsArray().Add((JsonNode)new JsonObject { ["type"] = "group", ["name"] = "Folder", ["layers"] = new JsonArray() });
        File.WriteAllText(MapPath, json.ToJsonString());

        Assert.Throws<InvalidDataException>(() => TiledMapReader.ReadForEditing(MapPath));
    }

    private static string? NameAt(TileMap map, string layer, int x, int y)
    {
        var gid = map.Layer(layer)!.GidAt(x, y);
        return map.TilesetFor(gid) is { } tileset ? tileset.TileNames![gid - tileset.FirstGid] : null;
    }
}
