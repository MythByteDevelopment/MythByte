using MythByte.Application.Accounts;
using MythByte.Application.World.Live;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.Localization;
using MythByte.Shared.Security;
using MythByte.Shared.World;
using MythByte.Shared.World.Notes;

namespace MythByte.Application.World.Notes;

public class MapNoteService(
    IMapNoteRepository notes,
    IWorldDocumentRepository documents,
    IUserRepository users,
    ILiveWorld live,
    TimeProvider timeProvider) : IMapNoteService
{
    private const int SaveAttempts = 5;

    private static readonly IReadOnlyList<UserRole> TeamRoles = Enum.GetValues<UserRole>().Where(IsTeamRole).ToList();

    public async Task<List<MapNoteResponse>> ListAsync(Guid? mapId) =>
        (await notes.ListAsync(mapId)).Select(n => n.ToResponse()).ToList();

    public async Task<List<MapNoteTeammate>> ListTeamAsync() =>
        (await users.ListByRolesAsync(TeamRoles)).Select(u => u.ToTeammate()).ToList();

    public async Task<MapNoteResponse> CreateAsync(Guid userId, CreateMapNoteRequest request)
    {
        request.Validate();
        if (!await documents.ExistsAsync(WorldDocumentKind.Map, request.MapId))
            throw TextErrors.NotFound(WorldDocumentMessages.NotFound);

        var note = new MapNote
        {
            MapId = request.MapId,
            X = request.Area.X,
            Y = request.Area.Y,
            Width = request.Area.Width,
            Height = request.Area.Height,
            Text = request.Text.Trim(),
            AuthorId = userId
        };
        await notes.AddAsync(note);

        return await ShowAsync(note.Id);
    }

    public Task<MapNoteResponse> EditAsync(Guid id, MapNoteTextRequest request)
    {
        request.Validate();

        return ChangeAsync(id, note => note.Text = request.Text.Trim());
    }

    public Task<MapNoteResponse> MoveAsync(Guid id, MapNoteArea area)
    {
        area.Validate();

        return ChangeAsync(id, note =>
        {
            note.X = area.X;
            note.Y = area.Y;
            note.Width = area.Width;
            note.Height = area.Height;
        });
    }

    public async Task<MapNoteResponse> AssignAsync(Guid id, AssignMapNoteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.AccountId is { } accountId && (await users.GetByIdAsync(accountId) is not { } user || !IsTeamRole(user.Role)))
            throw TextErrors.Invalid(MapNoteMessages.AssigneeInvalid);

        return await ChangeAsync(id, note => note.AssigneeId = request.AccountId);
    }

    public Task<MapNoteResponse> ResolveAsync(Guid userId, Guid id, ResolveMapNoteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return ChangeAsync(id, note =>
        {
            if (request.Resolved == note.ResolvedAt.HasValue)
                return;

            note.ResolvedAt = request.Resolved ? timeProvider.GetUtcNow().UtcDateTime : null;
            note.ResolverId = request.Resolved ? userId : null;
        });
    }

    public Task<MapNoteResponse> ReplyAsync(Guid userId, Guid id, MapNoteTextRequest request)
    {
        request.Validate();

        return ChangeAsync(id, note => notes.AddReply(new MapNoteReply { NoteId = note.Id, Text = request.Text.Trim(), AuthorId = userId }));
    }

    public async Task DeleteAsync(Guid id)
    {
        var mapId = await StoreAsync(id, notes.Remove);

        await live.TellAsync(mapId, e => e.NoteDeleted(mapId, id));
    }

    private async Task<MapNoteResponse> ChangeAsync(Guid id, Action<MapNote> change)
    {
        await StoreAsync(id, change);

        return await ShowAsync(id);
    }

    private async Task<Guid> StoreAsync(Guid id, Action<MapNote> change)
    {
        for (var attempt = 1; attempt <= SaveAttempts; attempt++)
        {
            var note = await notes.FindAsync(id) ?? throw TextErrors.NotFound(MapNoteMessages.NotFound);
            note.Version++;
            change(note);
            if (await notes.TrySaveAsync())
                return note.MapId;
        }

        throw TextErrors.Conflict(MapNoteMessages.Conflict);
    }

    private async Task<MapNoteResponse> ShowAsync(Guid id)
    {
        var note = (await notes.GetInfoAsync(id) ?? throw TextErrors.NotFound(MapNoteMessages.NotFound)).ToResponse();
        await live.TellAsync(note.MapId, e => e.NoteChanged(note.MapId, note));

        return note;
    }

    private static bool IsTeamRole(UserRole role) => Permissions.Allows(Permissions.Developer, role.ToAccountRole());
}
