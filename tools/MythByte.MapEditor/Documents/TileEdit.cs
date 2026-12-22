using MythByte.Shared.Maps;

namespace MythByte.MapEditor.Documents;

public sealed class TileEdit(IReadOnlyList<TileChange> changes, IReadOnlyList<Tileset> tilesetsBefore, IReadOnlyList<Tileset> tilesetsAfter) : IMapEdit
{
    public void Apply(MapDocument document)
    {
        document.SetTilesets(tilesetsAfter);
        foreach (var change in changes)
            document.SetRaw(change.Layer, change.Index, change.AfterGid, 0);
    }

    public void Revert(MapDocument document)
    {
        foreach (var change in changes)
            document.SetRaw(change.Layer, change.Index, change.BeforeGid, change.BeforeFlip);
        document.SetTilesets(tilesetsBefore);
    }
}
