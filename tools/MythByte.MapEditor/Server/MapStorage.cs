using Microsoft.Extensions.Options;
using MythByte.MapEditor.Content;
using MythByte.MapEditor.Documents;
using MythByte.MapEditor.Editing;
using MythByte.MapEditor.Options;
using MythByte.Shared.Accounts;
using MythByte.Shared.Api;
using MythByte.Shared.Localization;
using MythByte.Shared.Maps;
using MythByte.Shared.Responses;
using MythByte.Shared.Security;
using MythByte.Shared.World;

namespace MythByte.MapEditor.Server;

public class MapStorage(
    EditorSession session,
    IDeveloperApi api,
    ServerWork work,
    DraftStore drafts,
    ContentPaths paths,
    LanguageCatalog texts,
    IOptions<MapEditorOptions> options)
{
    private const string ServerProblemPrefix = "error.";

    private List<WorldDocumentSummary> _maps = [];

    public event Action? MapsChanged;
    public event Action<string>? LoginNeeded;
    public event Action<SaveConflict>? ConflictFound;
    public event Action<IReadOnlyList<OlderTileset>>? OlderTilesetsFound;

    public AccountResponse? Account => api.Account;
    public bool CanEdit => Account is { } account && Permissions.Allows(Permissions.Developer, account.Role);

    public IReadOnlyList<string> Names =>
        CanEdit ? _maps.Select(m => m.Name).Union(drafts.Names()).Order(StringComparer.OrdinalIgnoreCase).ToList() : [];

    public bool IsOnServer(string name) => _maps.Any(m => m.Name == name);

    public bool HasDraft(string name) => drafts.Has(name);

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
            RefreshList();
        });

    public void LogOut()
    {
        api.SignOut();
        _maps = [];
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

    public void NewMap(string name, int width, int height)
    {
        RequireNewName(name);
        RequireNoDraft(name);
        if (width is < 1 or > WorldDocumentRules.MaxMapSize || height is < 1 or > WorldDocumentRules.MaxMapSize)
            throw new ArgumentException($"Width and height must be 1 to {WorldDocumentRules.MaxMapSize} tiles.");

        session.Show(MapDocument.Create(name, width, height, options.Value.UndoSteps));
        session.Report($"New map '{name}' ({width} x {height}). Save to put it on the server.");
    }

    public void OpenMap(string name) => Load(IdOf(name), name);

    public void OpenServerVersion(string name) => Load(IdOf(name), name, () => DiscardDraft(name));

    public void OpenDraft(string name)
    {
        var draft = drafts.Read(name);
        Show(draft.Id, draft.Name, draft.Version, draft.Content);
        session.Document!.History.MarkUnsaved();
        session.Report($"Opened your unsaved work on '{name}' from {draft.SavedAt.ToLocalTime():d MMM HH:mm}. Save to put it on the server.");
    }

    public void DiscardDraft(string name)
    {
        drafts.Delete(name);
        MapsChanged?.Invoke();
    }

    public void LoadServerVersion()
    {
        if (session.Document is { Id: { } id } document)
            Load(id, document.Name, () => DiscardDraft(document.Name));
    }

    public void Save(Action? then = null)
    {
        if (session.Document is not { } document)
            return;

        session.EndStroke();
        if (document.Id is not { } id)
        {
            Create(document, document.Name, then);
            return;
        }

        var content = ContentOf(document);
        Run($"Saving '{document.Name}'", () => api.SaveAsync(WorldDocumentType.Map, id, new SaveWorldDocumentRequest { Version = document.Version, Content = content }), response => FinishSave(document, content, response, then));
    }

    public void SaveCopy(string name)
    {
        if (session.Document is not { } document)
            return;

        RequireNewName(name);
        if (name != document.Name)
            RequireNoDraft(name);
        session.EndStroke();
        Create(document, name, null);
    }

    public void Rename(string name)
    {
        if (session.Document is not { } document || document.Name == name)
            return;

        RequireNewName(name);
        RequireNoDraft(name);
        if (document.Id is not { } id)
        {
            MoveDraft(document.Name, name);
            document.Rename(name);
            session.Report($"This map is now called '{name}'. Save to put it on the server.");
            return;
        }

        var previous = document.Name;
        Run($"Renaming '{previous}'", () => api.RenameAsync(WorldDocumentType.Map, id, new RenameWorldDocumentRequest { Name = name }), response =>
        {
            if (!Check(response))
                return;

            MoveDraft(previous, response.Value!.Name);
            document.Rename(response.Value.Name);
            Remember(response.Value);
            session.Report($"Renamed '{previous}' to '{document.Name}'.");
        });
    }

    public void Delete()
    {
        if (session.Document is not { Id: { } id } document)
            return;

        Run($"Deleting '{document.Name}'", () => api.DeleteAsync(WorldDocumentType.Map, id), response =>
        {
            if (!Check(response))
                return;

            _maps.RemoveAll(m => m.Id == id);
            drafts.Delete(document.Name);
            session.Close();
            session.Report($"Deleted '{document.Name}'. Bring it back with File, Deleted maps.");
            MapsChanged?.Invoke();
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
        if (session.Document is { IsDirty: true })
            throw new InvalidOperationException("Save the map before refreshing the tilesets.");

        session.Brush = null;
        if (session.LoadContent())
            session.Report("Tilesets and sprites reloaded.");
        if (!CanEdit)
            return;

        RefreshList(() =>
        {
            if (session.Document is { Id: { } id } document)
                Load(id, document.Name, session.ReportTilesetProblems);
        });
    }

    private void Load(Guid id, string name, Action? then = null) =>
        Run($"Opening '{name}'", () => api.GetAsync(WorldDocumentType.Map, id), response =>
        {
            if (!Check(response))
                return;

            var map = response.Value!;
            Show(map.Id, map.Name, map.Version, map.Content);
            Remember(map);
            then?.Invoke();
        });

    private void Show(Guid? id, string name, int version, string content)
    {
        var document = MapDocument.Open(id, name, version, ServerMapFormat.Read(content, name, paths.Maps), options.Value.UndoSteps);
        session.Show(document);

        var missing = document.MissingTiles.Count;
        session.Report(missing == 0 ? $"Opened '{name}'." : $"Opened '{name}': {missing} tiles use a name that no longer exists.", missing > 0);

        var older = OlderTileset.FindIn(document.Map);
        if (older.Count > 0)
            OlderTilesetsFound?.Invoke(older);
    }

    private void Create(MapDocument document, string name, Action? then)
    {
        var content = ContentOf(document);
        Run($"Saving '{name}'", () => api.CreateAsync(WorldDocumentType.Map, new CreateWorldDocumentRequest { Name = name, Content = content }), response => FinishSave(document, content, response, then));
    }

    private void FinishSave(MapDocument document, string content, ApiResponse<WorldDocumentSummary> response, Action? then)
    {
        if (response.Succeeded)
        {
            var draftName = document.Name;
            document.MarkSaved(response.Value!);
            Remember(response.Value!);
            session.Report($"Saved '{document.Name}'.");
            DiscardDraft(draftName);
            then?.Invoke();
            return;
        }

        var message = texts.InEnglish(response);
        if (response.MessageKey == WorldDocumentMessages.ConflictKey || response.MessageKey == WorldDocumentMessages.NotFound.Key)
        {
            session.Report(message, true);
            ConflictFound?.Invoke(new SaveConflict(message, response.MessageKey == WorldDocumentMessages.ConflictKey));
            return;
        }

        if (response.MessageKey?.StartsWith(ServerProblemPrefix, StringComparison.Ordinal) ?? true)
        {
            session.Report($"{message} The map is not saved, but it is still open.", true);
            KeepDraft(document, content);
            session.Report($"{message} Your work is kept on this computer; save again later.", true);
        }
        else
        {
            session.Report(message, true);
        }

        AskLoginWhenExpired(response);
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
        if (response.MessageKey != ApiMessages.NotLoggedIn.Key)
            return;

        api.SignOut();
        if (session.Document is { IsDirty: true } document)
            KeepDraft(document, ContentOf(document));
        LoginNeeded?.Invoke("Your login has expired. Log in again to continue; your work is still open.");
    }

    private void KeepDraft(MapDocument document, string content) =>
        drafts.Keep(new MapDraft(document.Id, document.Name, document.Version, content, DateTime.UtcNow));

    private void Remember(WorldDocumentSummary map)
    {
        _maps.RemoveAll(m => m.Id == map.Id);
        _maps.Add(map);
        MapsChanged?.Invoke();
    }

    private Guid IdOf(string name) =>
        _maps.FirstOrDefault(m => m.Name == name)?.Id ?? throw new ArgumentException($"Map '{name}' is not on the server.");

    private void MoveDraft(string from, string to)
    {
        if (!drafts.Has(from))
            return;

        drafts.Keep(drafts.Read(from) with { Name = to });
        DiscardDraft(from);
    }

    private void RequireNoDraft(string name)
    {
        if (drafts.Has(name))
            throw new ArgumentException($"There is unsaved work called '{name}' on this computer.");
    }

    private void RequireNewName(string name)
    {
        if (WorldDocumentRules.NameProblem(name) is { } problem)
            throw new ArgumentException(texts.InEnglish(problem));

        if (IsOnServer(name))
            throw new ArgumentException(texts.InEnglish(WorldDocumentMessages.NameTaken(name)));
    }

    private string ContentOf(MapDocument document) => ServerMapFormat.Write(document.Map, paths.Maps);
}
