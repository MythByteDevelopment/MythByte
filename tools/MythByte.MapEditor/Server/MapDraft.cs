namespace MythByte.MapEditor.Server;

public sealed record MapDraft(Guid? Id, string Name, int Version, string Content, DateTime SavedAt);
