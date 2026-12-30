namespace MythByte.Shared.World.Notes;

public sealed record MapNoteTeammate
{
    public required Guid Id { get; init; }
    public required string Username { get; init; }
}
