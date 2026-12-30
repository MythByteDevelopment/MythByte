using Microsoft.Xna.Framework;
using MythByte.MapEditor.Documents;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Live;
using MythByte.Shared.Api;
using MythByte.Shared.Localization;
using MythByte.Shared.Responses;
using MythByte.Shared.World;
using MythByte.Shared.World.History;

namespace MythByte.MapEditor.History;

public class MapHistory(EditorSession session, IDeveloperApi api, LiveBatchFormat format, LanguageCatalog texts)
{
    private const float RefreshInterval = 3f;

    private readonly HistoryRequest<WorldHistoryPage> _page = new();
    private readonly HistoryRequest<List<WorldCellChange>> _cellPage = new();
    private readonly HistoryRequest<WorldBlame> _blaming = new();
    private readonly HistoryRequest<List<WorldDeletedObject>> _deleted = new();
    private readonly HistoryRequest<WorldRevertPreview> _previewing = new();
    private readonly List<WorldChangeSummary> _changes = [];
    private MapDocument? _document;
    private float _sinceRefresh;
    private int _refreshedRevision = -1;
    private bool _wasOpen;

    public bool IsOpen => session is { Tool: EditorTool.History, Document: not null };
    public bool IsLoading => _page.IsBusy || _cellPage.IsBusy || _previewing.IsBusy;
    public bool ShowBlame { get; private set; }
    public BlameMap? Blame { get; private set; }
    public IReadOnlyList<WorldPerson> People { get; private set; } = [];
    public IReadOnlyList<WorldChangeSummary> Changes => _changes;
    public bool HasMore { get; private set; }
    public WorldPerson? Person { get; private set; }
    public string? Layer { get; private set; }
    public DateTime? From { get; private set; }
    public DateTime? To { get; private set; }
    public Rectangle? Area { get; private set; }
    public Point? Cell { get; private set; }
    public IReadOnlyList<WorldCellChange> CellChanges { get; private set; } = [];
    public Guid? SelectedChangeId { get; set; }
    public RevertPreview? Preview { get; private set; }
    public bool CanRevertShown => Cell is null && _changes.Count > 0 && (Person is not null || From is not null || Area is not null);

    public void Update(float elapsedSeconds)
    {
        if (!ReferenceEquals(_document, session.Document))
            Reset();

        _page.Update();
        _cellPage.Update();
        _blaming.Update();
        _deleted.Update();
        _previewing.Update();
        if (_document is not { } document)
            return;

        if (!IsOpen && (Preview is not null || _previewing.IsBusy))
            CancelPreview();
        if (IsOpen && !_wasOpen)
            _refreshedRevision = -1;
        _wasOpen = IsOpen;

        _sinceRefresh += elapsedSeconds;
        if ((!IsOpen && !ShowBlame) || _refreshedRevision == document.Revision || document.Edits.HasPending)
            return;
        if (_refreshedRevision >= 0 && _sinceRefresh < RefreshInterval)
            return;

        _refreshedRevision = document.Revision;
        _sinceRefresh = 0;
        if (IsOpen && _changes.Count <= WorldHistoryQuery.PageSize)
            Load(0);
        if (IsOpen && Cell is { } cell)
            LoadCell(cell);
        if (ShowBlame)
            LoadBlame();
    }

    public void ToggleBlame()
    {
        ShowBlame = !ShowBlame;
        if (ShowBlame)
            LoadBlame();
        else
            _blaming.Cancel();
    }

    public void FilterPerson(WorldPerson? person)
    {
        Person = person;
        ReloadList();
    }

    public void FilterLayer(string? layer)
    {
        Layer = layer;
        ReloadList();
    }

    public void FilterDates(DateTime? from, DateTime? to)
    {
        if (from is not null && to is not null && from >= to)
            throw new ArgumentException("The start date must be before the end date.");

        From = from;
        To = to;
        ReloadList();
    }

    public void FilterArea(Rectangle? area)
    {
        Area = area is { } chosen && _document is { } document ? Rectangle.Intersect(chosen, new Rectangle(0, 0, document.Map.Width, document.Map.Height)) : null;
        if (Area is { IsEmpty: true })
            Area = null;
        ReloadList();
    }

    public void ShowCell(Point cell, int? objectId)
    {
        if (_document is not { } document || !document.Map.IsInside(cell.X, cell.Y))
            return;

        Cell = cell;
        CellObjectId = objectId;
        CellChanges = [];
        SelectedChangeId = null;
        LoadCell(cell);
    }

    public void ShowList()
    {
        Cell = null;
        CellChanges = [];
        SelectedChangeId = null;
        _cellPage.Cancel();
    }

    public void LoadMore() => Load(_changes.Count);

    public void ListDeletedObjects(Action<IReadOnlyList<WorldDeletedObject>> show)
    {
        if (_document is not { } document)
            return;

        _deleted.Start(api.ListDeletedObjectsAsync(WorldDocumentType.Map, document.Id), response =>
        {
            if (Check(response))
                show(response.Value!);
        });
    }

    public void PreviewSelected()
    {
        if (SelectedChangeId is { } changeId)
            StartPreview(new WorldRevertRequest { ChangeId = changeId });
    }

    public void PreviewShown() => StartPreview(Request(false));

    public void PreviewObject(WorldDeletedObject deleted) =>
        StartPreview(new WorldRevertRequest { ChangeId = deleted.ChangeId, ObjectId = deleted.ObjectId });

    public void ToggleNewer()
    {
        if (Preview?.Request is { } request)
            StartPreview(Copy(request, !request.IncludeNewer));
    }

    public void CancelPreview()
    {
        _previewing.Cancel();
        Preview = null;
        if (_document is not null)
            _document.ChangedKeys = null;
    }

    public void ApplyPreview()
    {
        if (_document is not { } document || Preview is not { } preview)
            return;

        RequireTilesets(document, preview);
        var changedNow = document.ChangedKeys ?? [];
        var skipped = preview.Changes.Count(c => changedNow.Contains(c.Key));
        var changes = preview.Changes.Where(c => !changedNow.Contains(c.Key) && !Equals(document.Get(c.Key), c.Value)).ToList();
        CancelPreview();
        document.Revert(changes);
        session.Report($"Turned back {HistoryText.Counts(changes.Select(c => c.Key))}.{(skipped > 0 ? $" {skipped} changed in the meantime and stayed." : string.Empty)} Undo takes it back.");
    }

    private int? CellObjectId { get; set; }

    private void StartPreview(WorldRevertRequest request)
    {
        if (_document is not { } document)
            return;

        CancelPreview();
        session.Tool = EditorTool.History;
        document.ChangedKeys = [];
        _previewing.Start(api.PreviewRevertAsync(WorldDocumentType.Map, document.Id, request), response =>
        {
            if (!Check(response))
            {
                CancelPreview();
                return;
            }

            var answer = response.Value!;
            var changes = format.Read(document, answer.Edits).ToList();
            if (changes.Count == 0 && answer.Newer == 0)
            {
                CancelPreview();
                session.Report("There is nothing to turn back: the map already looks like before.");
                return;
            }

            Preview = new RevertPreview(request, changes, answer.Newer, answer.NewerBy);
        });
    }

    private void Reset()
    {
        if (_document is not null)
            _document.ChangedKeys = null;
        var isSameMap = _document is not null && _document.Id == session.Document?.Id;
        _document = session.Document;
        _page.Cancel();
        _cellPage.Cancel();
        _blaming.Cancel();
        _deleted.Cancel();
        _previewing.Cancel();
        _refreshedRevision = -1;
        Preview = null;
        if (isSameMap)
            return;

        _changes.Clear();
        HasMore = false;
        People = [];
        Blame = null;
        Person = null;
        Layer = null;
        From = null;
        To = null;
        Area = null;
        ShowList();
    }

    private void ReloadList()
    {
        ShowList();
        _changes.Clear();
        HasMore = false;
        Load(0);
    }

    private void Load(int skip)
    {
        if (_document is not { } document)
            return;

        var filter = Request(false);
        var query = new WorldHistoryQuery
        {
            UserId = filter.UserId,
            From = filter.From,
            To = filter.To,
            Layer = filter.Layer,
            X = filter.X,
            Y = filter.Y,
            Width = filter.Width,
            Height = filter.Height,
            Skip = skip
        };
        _page.Start(api.ListHistoryAsync(WorldDocumentType.Map, document.Id, query), response =>
        {
            if (!Check(response))
                return;

            if (skip == 0)
                _changes.Clear();
            var known = _changes.Select(c => c.Id).ToHashSet();
            _changes.AddRange(response.Value!.Changes.Where(c => !known.Contains(c.Id)));
            HasMore = response.Value.HasMore;
            People = response.Value.People;
        });
    }

    private void LoadCell(Point cell) =>
        _cellPage.Start(api.GetHistoryAtAsync(WorldDocumentType.Map, _document!.Id, cell.X, cell.Y, CellObjectId), response =>
        {
            if (Check(response))
                CellChanges = response.Value!;
        });

    private void LoadBlame()
    {
        if (_document is not { } document)
            return;

        _blaming.Start(api.GetBlameAsync(WorldDocumentType.Map, document.Id), response =>
        {
            if (Check(response))
                Blame = new BlameMap(response.Value!, document.Map.Width, document.Map.Height);
        });
    }

    private WorldRevertRequest Request(bool includeNewer) => new()
    {
        UserId = Person?.Id,
        From = From,
        To = To,
        Layer = Layer,
        X = Area?.X,
        Y = Area?.Y,
        Width = Area?.Width,
        Height = Area?.Height,
        IncludeNewer = includeNewer
    };

    private static WorldRevertRequest Copy(WorldRevertRequest request, bool includeNewer) => new()
    {
        ChangeId = request.ChangeId,
        UserId = request.UserId,
        From = request.From,
        To = request.To,
        Layer = request.Layer,
        ObjectId = request.ObjectId,
        X = request.X,
        Y = request.Y,
        Width = request.Width,
        Height = request.Height,
        IncludeNewer = includeNewer
    };

    private static void RequireTilesets(MapDocument document, RevertPreview preview)
    {
        var missing = preview.Changes
            .Select(c => c.Value as PlacedTile ?? (c.Value as PlacedObject)?.Tile)
            .FirstOrDefault(t => t is not null && document.FindTileset(t.TilesetKey) is null);
        if (missing is not null)
            throw new InvalidOperationException($"This uses tileset '{Path.GetFileName(missing.TilesetKey)}', which is not on this computer. Update the map editor, or pull the latest version from Git and press F5.");
    }

    private bool Check<T>(ApiResponse<T> response)
    {
        if (response.Succeeded)
            return true;

        session.Report(texts.InEnglish(response), true);
        return false;
    }
}
