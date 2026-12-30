using MythByte.Shared.World.Notes;

namespace MythByte.Application.World.Notes;

public interface IMapNoteService
{
    Task<List<MapNoteResponse>> ListAsync(Guid? mapId);
    Task<List<MapNoteTeammate>> ListTeamAsync();
    Task<MapNoteResponse> CreateAsync(Guid userId, CreateMapNoteRequest request);
    Task<MapNoteResponse> EditAsync(Guid id, MapNoteTextRequest request);
    Task<MapNoteResponse> MoveAsync(Guid id, MapNoteArea area);
    Task<MapNoteResponse> AssignAsync(Guid id, AssignMapNoteRequest request);
    Task<MapNoteResponse> ResolveAsync(Guid userId, Guid id, ResolveMapNoteRequest request);
    Task<MapNoteResponse> ReplyAsync(Guid userId, Guid id, MapNoteTextRequest request);
    Task DeleteAsync(Guid id);
}
