using MythByte.MapEditor.Content;
using MythByte.MapEditor.Documents;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Live;
using MythByte.Shared.Accounts;
using MythByte.Shared.Api;
using MythByte.Shared.Localization;
using MythByte.Shared.Maps;
using MythByte.Shared.Responses;
using MythByte.Shared.Security;
using MythByte.Shared.World;
using MythByte.Shared.World.Live;

namespace MythByte.MapEditor.Server;

public class MapStorage(
    EditorSession session,
    IDeveloperApi api,
    ServerWork work,
    LiveSession live,
    LiveBatchFormat format,
    DraftStore drafts,
    ContentPaths paths,
    LanguageCatalog texts)
{
    private const float KeepInterval = 2f;

    private List<WorldDocumentSummary> _maps = [];
    private float _sinceKept;
    private int _keptRevision = -1;
    private bool _isKept;

    public event Action? MapsChanged;
    public event Action<string>? LoginNeeded;
    public event Action<MapDraft>? DraftFound;
    public event Action<IReadOnlyList<OlderTileset>>? OlderTilesetsFound;

    public AccountResponse? Account => api.Account;
    public bool CanEdit => Account is { } account && Permissions.Allows(Permissions.Developer, account.Role);
    public bool HasPending => session.Document?.Edits.HasPending ?? false;

    public IReadOnlyList<string> Names => CanEdit ? _maps.Select(m => m.Name).Order(StringComparer.OrdinalIgnoreCase).ToList() : [];

    public bool HasDraft(string name) => _maps.FirstOrDefault(m => m.Name == name) is { } map && drafts.Has(map.Id);

    public void Connect()
    {
        live.ConnectionLost += () => session.Report("The connection is gone. You can keep working; your changes are sent when it is back.", true);
        live.ConnectionRestored += () => session.Report("Connected. Everyone has the same map again.");
        live.Refused += message => session.Report($"{message} It was undone.", true);
        live.Renamed += OnRenamed;
        live.Deleted += by => CloseMap(by is null ? $"'{session.MapName}' no longer exists on the server." : $"'{session.MapName}' was deleted by {by}. Bring it back with File, Deleted maps.", true);
        live.Unusable += message => CloseMap(message, false);
        live.LoginRefused += _ => AskLogin();
    }

    public void Update(float elapsedSeconds)
    {
        live.Update(elapsedSeconds);
        _sinceKept += elapsedSeconds;
        if (session.Document is not { } document)
            return;

        if (_isKept && !document.Edits.HasPending)
        {
            drafts.Delete(document.Id, live.EditorId);
            _isKept = false;
            MapsChanged?.Invoke();
        }

        if (live.IsLive || _sinceKept < KeepInterval || _keptRevision == document.Revision)
            return;

        _sinceKept = 0;
        _keptRevision = document.Revision;
        session.Try(KeepPending);
    }

    public void LogIn(string name, string password) =>
        Run("Logging in", () => api.LoginAsync(new LoginRequest { Login = name, Password = password }), response =>
        {
            if (!response.Succeeded)
            {
                LoginNeeded?.Invoke(texts.InEnglish(response));
                return;
            }

            if (!CanEdit)
            {
                var message = $"'{Account!.Username}' has the role {Account.Role}. Ask an admin for the Developer role.";
                api.SignOut();
                LoginNeeded?.Invoke(message);
                return;
            }

            session.Report($"Logged in as '{Account!.Username}'.");
            live.Resume();
            RefreshList();
        });

    public void LogOut()
    {
        KeepPending();
        api.SignOut();
        _maps = [];
        _ = live.LogOutAsync();
        session.Close();
        MapsChanged?.Invoke();
        LoginNeeded?.Invoke(string.Empty);
    }

    public void RefreshList(Action? then = null) =>
        Run("Loading the map list", () => api.ListAsync(WorldDocumentType.Map), response =>
        {
            if (!Check(response))
                return;

            _maps = response.Value!;
            MapsChanged?.Invoke();
            then?.Invoke();
        });

    public void WhenSent(Action then, Action notConnected)
    {
        session.EndStroke();
        if (!HasPending)
            then();
        else if (!live.IsLive)
            notConnected();
        else
            work.Wait("Sending your last changes", () => !HasPending || !live.IsLive, () => session.Try(HasPending ? notConnected : then));
    }

    public void NewMap(string name, int width, int height)
    {
        RequireNewName(name);
        if (width is < 1 or > WorldDocumentRules.MaxMapSize || height is < 1 or > WorldDocumentRules.MaxMapSize)
            throw new ArgumentException($"Width and height must be 1 to {WorldDocumentRules.MaxMapSize} tiles.");

        Create(name, MapDocument.NewMap(width, height));
    }

    public void OpenMap(string name) => Load(IdOf(name), name);

    public void OpenMap(Guid id, string name, Action then) => Load(id, name, then);

    public void SendDraft(MapDraft draft)
    {
        if (session.Document is not { } document || document.Id != draft.MapId)
            return;

        document.Edit(format.Read(document, draft.Edits).Where(e => !Equals(document.Get(e.Key), e.Value)));
        DiscardDraft(draft);
        session.Report($"Sent your changes from {draft.SavedAt.ToLocalTime():d MMM HH:mm}. Undo takes them back.");
    }

    public void DiscardDraft(MapDraft draft)
    {
        drafts.Delete(draft.MapId, draft.EditorId);
        MapsChanged?.Invoke();
    }

    public void KeepPending()
    {
        if (session.Document is not { Edits.HasPending: true } document)
            return;

        drafts.Keep(new MapDraft(document.Id, live.EditorId, document.Name, document.Edits.PendingCount, format.Write(document, document.Edits.AllPending()), DateTime.UtcNow));
        _isKept = true;
        MapsChanged?.Invoke();
    }

    public void SaveCopy(string name)
    {
        if (session.Document is not { } document)
            return;

        RequireNewName(name);
        session.EndStroke();
        Create(name, TilesetSpacing.Compact(document.Map));
    }

    public void Rename(string name)
    {
        if (session.Document is not { } document || document.Name == name)
            return;

        RequireNewName(name);
        var previous = document.Name;
        Run($"Renaming '{previous}'", () => api.RenameAsync(WorldDocumentType.Map, document.Id, new RenameWorldDocumentRequest { Name = name }), response =>
        {
            if (!Check(response))
                return;

            document.Rename(response.Value!.Name);
            Remember(response.Value);
            session.Report($"Renamed '{previous}' to '{document.Name}'.");
        });
    }

    public void Delete()
    {
        if (session.Document is not { } document)
            return;

        Run($"Deleting '{document.Name}'", () => api.DeleteAsync(WorldDocumentType.Map, document.Id), response =>
        {
            if (Check(response) && session.Document?.Id == document.Id)
                CloseMap($"Deleted '{document.Name}'. Bring it back with File, Deleted maps.", true, false);
        });
    }

    public void ListDeleted(Action<IReadOnlyList<WorldDocumentSummary>> show) =>
        Run("Loading the deleted maps", () => api.ListAsync(WorldDocumentType.Map, true), response =>
        {
            if (Check(response))
                show(response.Value!);
        });

    public void Restore(WorldDocumentSummary map) =>
        Run($"Bringing back '{map.Name}'", () => api.RestoreAsync(WorldDocumentType.Map, map.Id), response =>
        {
            if (!Check(response))
                return;

            Remember(response.Value!);
            Load(map.Id, map.Name);
        });

    public void Reload()
    {
        if (HasPending)
            throw new InvalidOperationException("Wait until your changes are sent before refreshing the tilesets.");

        session.Brush = null;
        if (session.LoadContent())
            session.Report("Tilesets and sprites reloaded.");
        if (!CanEdit)
            return;

        RefreshList(() =>
        {
            if (session.Document is { } document)
                Load(document.Id, document.Name, session.ReportTilesetProblems);
        });
    }

    public void Send<T>(string label, Func<Task<ApiResponse<T>>> call, Action<T> done, Action? failed = null) =>
        Run(label, call, response =>
        {
            if (Check(response))
                done(response.Value!);
            else
                failed?.Invoke();
        });

    private void Load(Guid id, string name, Action? then = null) =>
        Run($"Opening '{name}'", () => live.OpenAsync(id), response =>
        {
            if (!response.Succeeded)
            {
                live.CancelOpening();
                Check(response);
                return;
            }

            try
            {
                Show(response.Value!);
            }
            catch
            {
                live.CancelOpening();
                throw;
            }

            then?.Invoke();
        });

    private void Show(LiveJoined joined)
    {
        var document = live.Show(joined);
        session.Show(document);
        _isKept = false;
        _keptRevision = document.Revision;

        var missing = document.MissingTiles.Count;
        session.Report(missing == 0 ? $"Opened '{document.Name}'." : $"Opened '{document.Name}': {missing} tiles use a name that no longer exists.", missing > 0);

        var older = OlderTileset.FindIn(document.Map);
        if (older.Count > 0)
            OlderTilesetsFound?.Invoke(older);
        if (drafts.Read(document.Id) is { } draft)
            DraftFound?.Invoke(draft);
    }

    private void Create(string name, TileMap map)
    {
        var content = ServerMapFormat.Write(map, paths.Maps);
        Run($"Creating '{name}'", () => api.CreateAsync(WorldDocumentType.Map, new CreateWorldDocumentRequest { Name = name, Content = content }), response =>
        {
            if (!Check(response))
                return;

            Remember(response.Value!);
            Load(response.Value!.Id, response.Value.Name);
        });
    }

    private void OnRenamed(string name, string by)
    {
        if (session.Document is not { } document || document.Name == name)
            return;

        var previous = document.Name;
        document.Rename(name);
        _maps = _maps.Select(m => m.Id != document.Id ? m : new WorldDocumentSummary { Id = m.Id, Name = name, Version = m.Version, UpdatedAt = m.UpdatedAt, UpdatedBy = m.UpdatedBy }).ToList();
        MapsChanged?.Invoke();
        session.Report(by.Length == 0 ? $"'{previous}' is now called '{name}'." : $"{by} renamed '{previous}' to '{name}'.");
    }

    private void CloseMap(string message, bool isDeleted, bool isError = true)
    {
        if (session.Document is not { } document)
            return;

        session.EndStroke();
        session.Try(KeepPending);
        live.Close();
        session.Close();
        if (isDeleted)
            _maps.RemoveAll(m => m.Id == document.Id);
        session.Report(message, isError);
        MapsChanged?.Invoke();
    }

    private void Run<T>(string label, Func<Task<ApiResponse<T>>> call, Action<ApiResponse<T>> done) =>
        work.Run(label, call, response => session.Try(() => done(response)));

    private bool Check<T>(ApiResponse<T> response)
    {
        if (response.Succeeded)
            return true;

        session.Report(texts.InEnglish(response), true);
        AskLoginWhenExpired(response);
        return false;
    }

    private void AskLoginWhenExpired<T>(ApiResponse<T> response)
    {
        if (response.MessageKey == ApiMessages.NotLoggedIn.Key)
            AskLogin();
    }

    private void AskLogin()
    {
        session.EndStroke();
        session.Try(KeepPending);
        api.SignOut();
        LoginNeeded?.Invoke("Your login has expired. Log in again to continue; your work is still open.");
    }

    private void Remember(WorldDocumentSummary map)
    {
        _maps.RemoveAll(m => m.Id == map.Id);
        _maps.Add(map);
        MapsChanged?.Invoke();
    }

    private Guid IdOf(string name) =>
        _maps.FirstOrDefault(m => m.Name == name)?.Id ?? throw new ArgumentException($"Map '{name}' is not on the server.");

    private void RequireNewName(string name)
    {
        if (WorldDocumentRules.NameProblem(name) is { } problem)
            throw new ArgumentException(texts.InEnglish(problem));

        if (_maps.Any(m => m.Name == name))
            throw new ArgumentException(texts.InEnglish(WorldDocumentMessages.NameTaken(name)));
    }
}
