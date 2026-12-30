namespace MythByte.Shared.World.Live;

public sealed record LiveObjectEdit(int Id, string Layer, LiveObject? Object, bool IsUndo);
