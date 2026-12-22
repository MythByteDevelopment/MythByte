namespace MythByte.Shared.Maps;

public sealed record TiledMapReadResult(TileMap Map, IReadOnlyList<MissingTile> MissingTiles);
