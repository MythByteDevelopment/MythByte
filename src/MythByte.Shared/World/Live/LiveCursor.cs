namespace MythByte.Shared.World.Live;

public sealed record LiveCursor(string Layer, int? X, int? Y)
{
    public static readonly LiveCursor None = new(string.Empty, null, null);
}
