using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.World.Backups;

namespace MythByte.Application.World.Backups;

public static class WorldBackupMapping
{
    public static WorldBackupSummary ToSummary(this WorldBackupInfo info) => new()
    {
        Id = info.Id,
        CreatedAt = info.CreatedAt,
        Reason = info.Reason.ToBackupType(),
        Name = info.Name,
        CreatedBy = info.CreatorName,
        DocumentCount = info.DocumentCount
    };

    public static WorldBackupResponse ToResponse(this WorldBackupInfo info, IEnumerable<WorldBackupDocumentInfo> documents) => new()
    {
        Id = info.Id,
        CreatedAt = info.CreatedAt,
        Reason = info.Reason.ToBackupType(),
        Name = info.Name,
        CreatedBy = info.CreatorName,
        DocumentCount = info.DocumentCount,
        Documents = documents.Select(d => d.ToSummary()).ToList()
    };

    public static WorldBackupDocumentSummary ToSummary(this WorldBackupDocumentInfo info) => new()
    {
        Id = info.DocumentId,
        Type = info.Kind.ToDocumentType(),
        Name = info.Name,
        Version = info.Version
    };

    public static WorldBackupDocumentResponse ToResponse(this WorldBackupDocument document) => new()
    {
        Id = document.DocumentId,
        Type = document.Kind.ToDocumentType(),
        Name = document.Name,
        Version = document.Version,
        Content = document.Content
    };

    public static WorldBackupType ToBackupType(this WorldBackupReason reason) => reason switch
    {
        WorldBackupReason.Daily => WorldBackupType.Daily,
        WorldBackupReason.Named => WorldBackupType.Named,
        WorldBackupReason.BeforeRestore => WorldBackupType.BeforeRestore,
        _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null)
    };
}
