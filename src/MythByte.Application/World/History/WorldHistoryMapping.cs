using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.Maps;
using MythByte.Shared.World.History;

namespace MythByte.Application.World.History;

public static class WorldHistoryMapping
{
    public static WorldHistoryFilter ToFilter(this WorldHistorySelection selection)
    {
        WorldEditKind? kind = selection.Layer switch
        {
            null => null,
            MapLayers.Objects => WorldEditKind.Object,
            WorldHistorySelection.SettingsLayer => WorldEditKind.Property,
            _ => WorldEditKind.Tile
        };

        return new WorldHistoryFilter
        {
            ChangeId = selection.ChangeId,
            UserId = selection.UserId,
            From = selection.From,
            To = selection.To,
            Kind = kind,
            Layer = kind == WorldEditKind.Tile ? selection.Layer : null,
            ObjectId = selection.ObjectId,
            Area = selection is { X: { } x, Y: { } y, Width: { } width, Height: { } height } ? new WorldArea(x, y, width, height) : null
        };
    }

    public static WorldChangeType ToType(this WorldChangeKind kind) => kind switch
    {
        WorldChangeKind.Created => WorldChangeType.Created,
        WorldChangeKind.Edited => WorldChangeType.Edited,
        WorldChangeKind.TurnedBack => WorldChangeType.TurnedBack,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    public static WorldChangeSummary ToSummary(this WorldChangeInfo change, IEnumerable<WorldEditCount> counts) => new()
    {
        Id = change.Id,
        At = change.At,
        By = change.UserName,
        Type = change.Kind.ToType(),
        Parts = counts.Select(c => new WorldChangePart(LayerOf(c.Kind, c.Name), c.Count)).ToList()
    };

    public static WorldPerson ToPerson(this WorldPersonInfo person) => new(person.Id, person.Name);

    public static WorldDeletedObject ToDeletedObject(this WorldEditInfo edit) => new()
    {
        ObjectId = edit.Number,
        ChangeId = edit.Change.Id,
        Description = HistoryObject.Describe(edit.Before!, edit.X, edit.Y),
        At = edit.Change.At,
        By = edit.Change.UserName
    };

    public static WorldCellChange ToCellChange(this WorldChangeInfo created) => new()
    {
        ChangeId = created.Id,
        At = created.At,
        By = created.UserName,
        Type = created.Kind.ToType()
    };

    public static WorldCellChange ToCellChange(this WorldEditInfo last, WorldEditInfo first, int x) => new()
    {
        ChangeId = last.Change.Id,
        At = last.Change.At,
        By = last.Change.UserName,
        Type = last.Change.Kind.ToType(),
        Layer = LayerOf(last.Kind, last.Name),
        Before = Describe(first.Kind, first.Before, first.Length, x - first.X, first.FromX ?? first.X, first.FromY ?? first.Y),
        After = Describe(last.Kind, last.After, last.Length, x - last.X, last.X, last.Y)
    };

    public static string LayerOf(WorldEditKind kind, string name) => kind switch
    {
        WorldEditKind.Object => MapLayers.Objects,
        WorldEditKind.Property => WorldHistorySelection.SettingsLayer,
        _ => name
    };

    private static string? Describe(WorldEditKind kind, string? value, int length, int index, int x, int y) =>
        value is null ? null
        : kind == WorldEditKind.Tile ? HistoryTiles.Read(value, length)[index]?.ToString()
        : HistoryObject.Describe(value, x, y);
}
