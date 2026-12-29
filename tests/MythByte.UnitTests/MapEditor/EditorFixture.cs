using System.Buffers.Binary;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Options;
using MythByte.MapEditor.Server;
using MythByte.Shared.Localization;

namespace MythByte.UnitTests.MapEditor;

public sealed class EditorFixture : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "mythbyte-editor-" + Guid.NewGuid());

    public EditorFixture()
    {
        Directory.CreateDirectory(Path.Combine(_directory, "Content", "Tilesets"));
        AddTileset("Outdoor/grass", 8, 2, 64, 64, "grass", "path", "path_b", "water", "sand", "stone", "mud", "snow");
        AddTileset("Outdoor/Town/house", 2, 2, 128, 192, "house_red", "house_blue");
        AddTileset("Markers/markers", 2, 2, 64, 64, "collision", "encounter");

        var options = Microsoft.Extensions.Options.Options.Create(new MapEditorOptions
        {
            WindowWidth = 1600,
            WindowHeight = 900,
            ContentDirectory = Path.Combine(_directory, "Content"),
            StampsDirectory = Path.Combine(_directory, "Stamps"),
            ApiBaseUrl = "https://api.test/",
            ApiTimeoutSeconds = 5,
            DraftsDirectory = Path.Combine(_directory, "Drafts"),
            ReleasesUrl = "https://api.test/",
            Repository = "Owner/Repo",
            UndoSteps = 100
        });
        Paths = new ContentPaths(options);
        Tilesets = new TilesetLibrary(Paths);
        Sprites = new SpriteLibrary(Paths);
        Stamps = new StampLibrary(Paths, Tilesets);
        Session = new EditorSession(Tilesets, Sprites, Stamps);
        Drafts = new DraftStore(options);
        Storage = new MapStorage(Session, Api, Work, Drafts, Paths, LanguageCatalog.Load(), options);
        Session.LoadContent();
        Storage.LogIn("dev", FakeDeveloperApi.Password);
    }

    public ContentPaths Paths { get; }
    public FakeDeveloperApi Api { get; } = new();
    public ServerWork Work { get; } = new();
    public DraftStore Drafts { get; }
    public MapStorage Storage { get; }
    public TilesetLibrary Tilesets { get; }
    public SpriteLibrary Sprites { get; }
    public StampLibrary Stamps { get; }
    public EditorSession Session { get; }

    public void Dispose() => Directory.Delete(_directory, true);

    public TileRef Tile(string tileset, int id) => new(Tilesets.PathOf(tileset + ".tsj"), id);

    public void UseTile(string tileset, int id) => Session.Brush = new Stamp(string.Empty, 1, 1, [new StampCell(0, 0, Tile(tileset, id))]);

    public void AddTileset(string name, int count, int columns, int tileWidth, int tileHeight, params string[] names)
    {
        var path = Path.Combine(_directory, "Content", "Tilesets", name + ".tsj");
        var stem = Path.GetFileNameWithoutExtension(path);
        var tiles = string.Join(", ", names.Select((n, id) => $$"""{ "id": {{id}}, "properties": [{ "name": "name", "type": "string", "value": "{{n}}" }] }"""));
        WritePng(Path.ChangeExtension(path, ".png"), columns * tileWidth, (count + columns - 1) / columns * tileHeight);
        File.WriteAllText(path,
            $$"""{ "type": "tileset", "name": "{{stem}}", "tilewidth": {{tileWidth}}, "tileheight": {{tileHeight}}, "tilecount": {{count}}, "columns": {{columns}}, "image": "{{stem}}.png", "tiles": [{{tiles}}] }""");
    }

    public void WriteTilesetImage(string name, int width, int height) => WritePng(Path.Combine(Paths.Tilesets, name), width, height);

    public void WriteSprite(string name, int width, int height)
    {
        WritePng(Path.Combine(Paths.Sprites, name), width, height);
        Sprites.Refresh();
    }

    private static void WritePng(string path, int width, int height)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var header = new byte[33];
        new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 13, 0x49, 0x48, 0x44, 0x52 }.CopyTo(header, 0);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(16), width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(20), height);
        File.WriteAllBytes(path, header);
    }
}
