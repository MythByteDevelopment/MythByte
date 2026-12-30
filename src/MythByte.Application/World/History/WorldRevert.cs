using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;

namespace MythByte.Application.World.History;

public static class WorldRevert
{
    public static RevertPlan Plan(IEnumerable<WorldEditInfo> edits, WorldHistoryFilter filter, bool includeNewer)
    {
        var states = new Dictionary<Place, State>();
        foreach (var edit in edits)
        {
            var selected = filter.Matches(edit.Change) && filter.Matches(edit);
            if (edit.Kind == WorldEditKind.Tile)
                FollowTiles(states, edit, selected, filter.Area);
            else
                Follow(states, new Place(edit.Kind, edit.Kind == WorldEditKind.Object ? string.Empty : edit.Name, edit.Number, 0, 0), edit, selected, edit.Before, edit.After);
        }

        var values = new List<RevertedValue>();
        var newerBy = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        var newer = 0;
        foreach (var (place, state) in states)
        {
            if (IsSame(state.Target, state.Current))
                continue;

            if (state.NewerBy is { } names)
            {
                newer++;
                newerBy.UnionWith(names);
                if (!includeNewer)
                    continue;
            }

            values.Add(new RevertedValue(place.Kind, state.Name, place.Number, place.X, place.Y, state.Target));
        }

        return new RevertPlan(values, newer, newerBy.ToList());
    }

    private static void FollowTiles(Dictionary<Place, State> states, WorldEditInfo edit, bool selected, WorldArea? area)
    {
        if (!selected && states.Count == 0)
            return;

        var before = HistoryTiles.Read(edit.Before, edit.Length);
        var after = HistoryTiles.Read(edit.After, edit.Length);
        for (var i = 0; i < edit.Length; i++)
        {
            var place = new Place(WorldEditKind.Tile, edit.Name, 0, edit.X + i, edit.Y);
            Follow(states, place, edit, selected && (area is null || area.Contains(place.X, place.Y)), before[i], after[i]);
        }
    }

    private static void Follow(Dictionary<Place, State> states, Place place, WorldEditInfo edit, bool selected, object? before, object? after)
    {
        if (!states.TryGetValue(place, out var state))
        {
            if (!selected)
                return;

            states[place] = state = new State { Name = edit.Name, Target = before };
        }
        else if (selected && state.NewerBy is not null)
        {
            state.Target = before;
            state.NewerBy = null;
        }
        else if (!selected)
        {
            state.NewerBy ??= [];
            if (edit.Change.UserName is { } name)
                state.NewerBy.Add(name);
        }

        state.Current = after;
    }

    private static bool IsSame(object? one, object? other) =>
        one is HistoryTile tile ? tile.IsSameAs(other as HistoryTile) : Equals(one, other);

    private readonly record struct Place(WorldEditKind Kind, string Name, int Number, int X, int Y);

    private sealed class State
    {
        public required string Name { get; init; }
        public object? Target { get; set; }
        public object? Current { get; set; }
        public HashSet<string>? NewerBy { get; set; }
    }
}
