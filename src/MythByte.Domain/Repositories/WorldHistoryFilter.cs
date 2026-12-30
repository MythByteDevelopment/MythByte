using MythByte.Domain.Enums;

namespace MythByte.Domain.Repositories;

public sealed record WorldHistoryFilter
{
    public Guid? ChangeId { get; init; }
    public Guid? UserId { get; init; }
    public DateTime? From { get; init; }
    public DateTime? To { get; init; }
    public WorldEditKind? Kind { get; init; }
    public string? Layer { get; init; }
    public int? ObjectId { get; init; }
    public WorldArea? Area { get; init; }

    public bool NeedsEdits => Kind is not null || Layer is not null || ObjectId is not null || Area is not null;

    public bool Matches(WorldChangeInfo change) =>
        (ChangeId is null || change.Id == ChangeId)
        && (UserId is null || change.UserId == UserId)
        && (From is null || change.At >= From)
        && (To is null || change.At < To);

    public bool Matches(WorldEditInfo edit) =>
        (Kind is null || edit.Kind == Kind)
        && (Layer is null || edit.Name == Layer)
        && (ObjectId is null || (edit.Kind == WorldEditKind.Object && edit.Number == ObjectId))
        && (Area is not { } area || area.Touches(edit));
}

public sealed record WorldArea(int X, int Y, int Width, int Height)
{
    public int Right => X + Width;
    public int Bottom => Y + Height;

    public bool Contains(int x, int y) => x >= X && x < Right && y >= Y && y < Bottom;

    public bool Touches(WorldEditInfo edit) => edit.Kind switch
    {
        WorldEditKind.Tile => edit.Y >= Y && edit.Y < Bottom && edit.X < Right && edit.X + edit.Length > X,
        WorldEditKind.Object => Contains(edit.X, edit.Y) || (edit is { FromX: { } fromX, FromY: { } fromY } && Contains(fromX, fromY)),
        _ => false
    };
}
