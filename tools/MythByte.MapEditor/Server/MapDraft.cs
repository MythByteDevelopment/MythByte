using MythByte.Shared.World.Live;

namespace MythByte.MapEditor.Server;

public sealed record MapDraft(Guid MapId, Guid EditorId, string Name, int Count, LiveBatch Edits, DateTime SavedAt);
