using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.World;

namespace MythByte.Application.World;

public static class WorldDocumentMapping
{
    public static WorldDocumentSummary ToSummary(this WorldDocumentInfo info) => new()
    {
        Id = info.Id,
        Name = info.Name,
        Version = info.Version,
        UpdatedAt = info.UpdatedAt,
        UpdatedBy = info.EditorName
    };

    public static WorldDocumentType ToDocumentType(this WorldDocumentKind kind) => kind switch
    {
        WorldDocumentKind.Map => WorldDocumentType.Map,
        WorldDocumentKind.Quest => WorldDocumentType.Quest,
        WorldDocumentKind.Dialog => WorldDocumentType.Dialog,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    public static WorldDocumentKind ToKind(this WorldDocumentType type) => type switch
    {
        WorldDocumentType.Map => WorldDocumentKind.Map,
        WorldDocumentType.Quest => WorldDocumentKind.Quest,
        WorldDocumentType.Dialog => WorldDocumentKind.Dialog,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };
}
