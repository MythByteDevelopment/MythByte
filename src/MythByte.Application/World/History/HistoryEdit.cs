using MythByte.Domain.Entities;
using MythByte.Domain.Enums;

namespace MythByte.Application.World.History;

public sealed record HistoryEdit(int Change, bool IsUndo, WorldEditKind Kind, string Name, string? Before, string? After)
{
    public int Number { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public int Length { get; init; } = 1;
    public int? FromX { get; init; }
    public int? FromY { get; init; }

    public WorldEdit ToEntity(Guid documentId, Guid changeId, int sequence) => new()
    {
        ChangeId = changeId,
        DocumentId = documentId,
        Sequence = sequence,
        Kind = Kind,
        Name = Name,
        Number = Number,
        X = X,
        Y = Y,
        Length = Length,
        FromX = FromX,
        FromY = FromY,
        Before = Before,
        After = After
    };
}
