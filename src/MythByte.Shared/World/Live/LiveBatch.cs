namespace MythByte.Shared.World.Live;

public sealed record LiveBatch
{
    public int Number { get; init; }
    public int SeenSequence { get; init; }
    public IReadOnlyList<LiveTileset> Tilesets { get; init; } = [];
    public IReadOnlyList<LiveTile> Tiles { get; init; } = [];
    public IReadOnlyList<LiveTileEdit> TileEdits { get; init; } = [];
    public IReadOnlyList<LiveObjectEdit> ObjectEdits { get; init; } = [];
    public IReadOnlyList<LivePropertyEdit> PropertyEdits { get; init; } = [];
    public IReadOnlyList<LiveNodeEdit> NodeEdits { get; init; } = [];
    public IReadOnlyList<LiveFieldEdit> FieldEdits { get; init; } = [];
}
