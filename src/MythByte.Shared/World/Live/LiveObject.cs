namespace MythByte.Shared.World.Live;

public sealed record LiveObject(
    string Type,
    string Name,
    double X,
    double Y,
    double Width,
    double Height,
    IReadOnlyDictionary<string, string> Properties,
    int Tile = LiveTileEdit.Empty);
