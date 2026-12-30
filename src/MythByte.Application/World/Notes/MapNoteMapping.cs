using MythByte.Domain.Entities;
using MythByte.Domain.Repositories;
using MythByte.Shared.World.Notes;

namespace MythByte.Application.World.Notes;

public static class MapNoteMapping
{
    public static MapNoteResponse ToResponse(this MapNoteInfo info) => new()
    {
        Id = info.Id,
        MapId = info.MapId,
        MapName = info.MapName,
        X = info.X,
        Y = info.Y,
        Width = info.Width,
        Height = info.Height,
        Text = info.Text,
        AuthorId = info.AuthorId,
        Author = info.AuthorName,
        CreatedAt = info.CreatedAt,
        AssigneeId = info.AssigneeId,
        Assignee = info.AssigneeName,
        ResolvedAt = info.ResolvedAt,
        ResolvedBy = info.ResolverName,
        Version = info.Version,
        Replies = info.Replies.Select(r => r.ToResponse()).ToList()
    };

    public static MapNoteReplyResponse ToResponse(this MapNoteReplyInfo info) => new()
    {
        Id = info.Id,
        Text = info.Text,
        Author = info.AuthorName,
        CreatedAt = info.CreatedAt
    };

    public static MapNoteTeammate ToTeammate(this User user) => new()
    {
        Id = user.Id,
        Username = user.Username
    };
}
