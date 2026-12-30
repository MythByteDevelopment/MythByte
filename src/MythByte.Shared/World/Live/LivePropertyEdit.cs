namespace MythByte.Shared.World.Live;

public sealed record LivePropertyEdit(string Name, string? Value, bool IsUndo, int Change = 0);
