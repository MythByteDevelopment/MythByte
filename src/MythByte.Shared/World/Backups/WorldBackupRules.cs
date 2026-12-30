using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.Shared.World.Backups;

public static class WorldBackupRules
{
    public static TextMessage? NameProblem(string? name) =>
        string.IsNullOrWhiteSpace(name) || name.Trim().Length > FieldLimits.WorldBackupNameMaxLength ? WorldBackupMessages.NameInvalid : null;
}
