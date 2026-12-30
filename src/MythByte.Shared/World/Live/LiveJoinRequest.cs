namespace MythByte.Shared.World.Live;

public sealed record LiveJoinRequest(WorldDocumentType Type, Guid DocumentId, Guid EditorId);
