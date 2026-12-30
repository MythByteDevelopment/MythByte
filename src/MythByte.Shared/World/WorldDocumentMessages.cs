using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.Shared.World;

public static class WorldDocumentMessages
{
    public const string ConflictKey = "world_document.conflict";

    public static readonly TextMessage ContentInvalid = new("world_document.content_invalid");
    public static readonly TextMessage ContentSize = TextMessage.With("world_document.content_size", ("max", FieldLimits.WorldDocumentContentMaxLength / (1024 * 1024)));
    public static readonly TextMessage EditInvalid = new("world_document.edit_invalid");
    public static readonly TextMessage MapInvalid = TextMessage.With("world_document.map_invalid", ("max", WorldDocumentRules.MaxMapSize));
    public static readonly TextMessage NameInvalid = TextMessage.With("world_document.name_invalid", ("max", FieldLimits.WorldDocumentNameMaxLength));
    public static readonly TextMessage NotFound = new("world_document.not_found");
    public static readonly TextMessage HistoryInvalid = new("world_document.history_invalid");
    public static readonly TextMessage RevertTooWide = new("world_document.revert_too_wide");
    public static readonly TextMessage TypeInvalid = new("world_document.type_invalid");

    public static TextMessage Conflict(string editor, string name) => TextMessage.With(ConflictKey, ("editor", editor), ("name", name));

    public static TextMessage NameTaken(string name) => TextMessage.With("world_document.name_taken", ("name", name));

    public static TextMessage NameDeleted(string name) => TextMessage.With("world_document.name_deleted", ("name", name));
}
