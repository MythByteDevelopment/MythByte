namespace MythByte.MapEditor.Server;

public sealed record SaveConflict(string Message, bool CanLoadServerVersion);
