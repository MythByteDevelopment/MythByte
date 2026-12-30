using MythByte.Shared.Validation;

namespace MythByte.Shared.World.Live;

public static class LiveCursorRules
{
    public static bool IsValid(LiveCursor? cursor) => cursor is { Layer.Length: <= FieldLimits.LiveNameMaxLength };
}
