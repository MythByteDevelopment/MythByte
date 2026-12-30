namespace MythByte.Application.World.Live;

internal sealed record LiveSnapshot(string Content, int Sequence, Guid? UserId, LiveHistorySnapshot History);
