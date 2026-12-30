using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.Shared.World.Notes;

public static class MapNoteRules
{
    public static TextMessage? TextProblem(string? text) =>
        string.IsNullOrWhiteSpace(text) || text.Length > FieldLimits.MapNoteTextMaxLength || text.Any(char.IsControl)
            ? MapNoteMessages.TextInvalid
            : null;

    public static TextMessage? AreaProblem(MapNoteArea? area) =>
        area is not null && FitsOnMap(area.X, area.Width) && FitsOnMap(area.Y, area.Height)
            ? null
            : MapNoteMessages.AreaInvalid;

    private static bool FitsOnMap(int start, int length) =>
        start >= 0 && length is >= 1 and <= WorldDocumentRules.MaxMapSize && start <= WorldDocumentRules.MaxMapSize - length;
}
