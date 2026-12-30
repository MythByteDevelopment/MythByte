using System.Text.Json;
using MythByte.Application.World.Live;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.Localization;
using MythByte.Shared.World;
using MythByte.Shared.World.History;

namespace MythByte.Application.World.History;

public class WorldHistoryService(IWorldDocumentRepository documents, IWorldHistoryRepository history, ILiveWorld live) : IWorldHistoryService
{
    private const int MaxCellChanges = 200;
    private const int MaxDeletedObjects = 500;

    public async Task<WorldHistoryPage> ListAsync(WorldDocumentType type, Guid id, WorldHistoryQuery query)
    {
        query.Validate();
        await PrepareAsync(type, id);

        var changes = await history.ListAsync(id, query.ToFilter(), query.Skip, WorldHistoryQuery.PageSize + 1);
        var shown = changes.Take(WorldHistoryQuery.PageSize).ToList();
        var counts = (await history.CountAsync(shown.Select(c => c.Id).ToList())).ToLookup(c => c.ChangeId);
        var people = await history.PeopleAsync(id);

        return new WorldHistoryPage
        {
            Changes = shown.Select(c => c.ToSummary(counts[c.Id])).ToList(),
            People = people.Select(p => p.ToPerson()).ToList(),
            HasMore = changes.Count > shown.Count
        };
    }

    public async Task<List<WorldCellChange>> AtAsync(WorldDocumentType type, Guid id, int x, int y, int? objectId)
    {
        await PrepareAsync(type, id);

        var edits = await history.AtAsync(id, x, y, objectId, MaxCellChanges);
        var changes = edits
            .GroupBy(e => (e.Change.Id, e.Kind, e.Name))
            .Select(g => g.First().ToCellChange(g.Last(), x))
            .ToList();
        if (await history.GetCreatedAsync(id) is { } created)
            changes.Add(created.ToCellChange());

        return changes;
    }

    public async Task<WorldBlame> BlameAsync(WorldDocumentType type, Guid id)
    {
        await PrepareAsync(type, id);

        var people = (await history.PeopleAsync(id)).Select(p => p.ToPerson()).ToList();
        var numbers = people.Select((p, i) => (p.Id, Index: i)).ToDictionary(p => p.Id, p => p.Index);
        var rows = new SortedDictionary<int, int?[]>();
        var objects = new Dictionary<int, int>();
        foreach (var edit in await history.NewestFirstAsync(id))
        {
            var person = NumberOf(edit.UserId);
            if (edit.Kind == WorldEditKind.Object)
            {
                objects.TryAdd(edit.Number, person);
                continue;
            }

            if (!rows.TryGetValue(edit.Y, out var row))
                rows[edit.Y] = row = new int?[WorldDocumentRules.MaxMapSize];
            for (var x = edit.X; x < edit.X + edit.Length; x++)
                row[x] ??= person;
        }

        return new WorldBlame
        {
            People = people,
            Creator = NumberOf((await history.GetCreatedAsync(id))?.UserId),
            Runs = rows.SelectMany(r => RunsOf(r.Key, r.Value)).ToList(),
            Objects = objects
        };

        int NumberOf(Guid? userId) => userId is { } known && numbers.TryGetValue(known, out var number) ? number : WorldBlame.Unknown;
    }

    public async Task<List<WorldDeletedObject>> DeletedObjectsAsync(WorldDocumentType type, Guid id)
    {
        await PrepareAsync(type, id);

        return (await history.DeletedObjectsAsync(id, MaxDeletedObjects)).Select(e => e.ToDeletedObject()).ToList();
    }

    public async Task<WorldRevertPreview> PreviewRevertAsync(WorldDocumentType type, Guid id, WorldRevertRequest request)
    {
        request.Validate();
        await PrepareAsync(type, id);

        var filter = request.ToFilter();
        var plan = WorldRevert.Plan(await history.FromFirstMatchAsync(id, filter), filter, request.IncludeNewer);
        var width = plan.Values.Any(v => v.Kind == WorldEditKind.Tile) ? await WidthOfAsync(id) : 0;

        return new WorldRevertPreview { Edits = plan.ToBatch(width), Newer = plan.Newer, NewerBy = plan.NewerBy.ToList() };
    }

    private async Task PrepareAsync(WorldDocumentType type, Guid id)
    {
        type.Validate();
        await live.SaveAsync(id);

        if (!await documents.ExistsAsync(type.ToKind(), id))
            throw TextErrors.NotFound(WorldDocumentMessages.NotFound);
    }

    private async Task<int> WidthOfAsync(Guid id)
    {
        using var content = JsonDocument.Parse(await documents.GetContentAsync(id) ?? throw TextErrors.NotFound(WorldDocumentMessages.NotFound));

        return content.RootElement.GetProperty("width").GetInt32();
    }

    private static IEnumerable<int> RunsOf(int y, int?[] row)
    {
        for (var x = 0; x < row.Length;)
        {
            var start = x;
            while (x < row.Length && row[x] == row[start])
                x++;
            if (row[start] is not { } person)
                continue;

            yield return start;
            yield return y;
            yield return x - start;
            yield return person;
        }
    }
}
