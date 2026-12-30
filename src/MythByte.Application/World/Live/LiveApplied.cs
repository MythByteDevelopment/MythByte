using MythByte.Application.World.History;
using MythByte.Shared.World.Live;

namespace MythByte.Application.World.Live;

public sealed record LiveApplied(LiveBatch Batch, IReadOnlyList<HistoryEdit> History);
