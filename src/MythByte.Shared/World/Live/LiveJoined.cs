namespace MythByte.Shared.World.Live;

public sealed record LiveJoined(
    Guid DocumentId,
    string Name,
    string Content,
    Guid SessionId,
    int Sequence,
    int SavedSequence,
    int LastBatch,
    IReadOnlyList<LivePerson> People);
