using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.Shared.World.Notes;

public static class MapNoteMessages
{
    public static readonly TextMessage AreaInvalid = new("map_note.area_invalid");
    public static readonly TextMessage AssigneeInvalid = new("map_note.assignee_invalid");
    public static readonly TextMessage Conflict = new("map_note.conflict");
    public static readonly TextMessage NotFound = new("map_note.not_found");
    public static readonly TextMessage TextInvalid = TextMessage.With("map_note.text_invalid", ("max", FieldLimits.MapNoteTextMaxLength));
}
