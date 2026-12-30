using MythByte.Domain.Entities;

namespace MythByte.Application.World.Live;

internal sealed record LiveHistorySnapshot(int Count, IEnumerable<WorldChange> Changes, IEnumerable<WorldEdit> Edits);
