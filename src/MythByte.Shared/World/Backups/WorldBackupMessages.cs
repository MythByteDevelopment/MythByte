using MythByte.Shared.Localization;
using MythByte.Shared.Validation;

namespace MythByte.Shared.World.Backups;

public static class WorldBackupMessages
{
    public static readonly TextMessage NameInvalid = TextMessage.With("world_backup.name_invalid", ("max", FieldLimits.WorldBackupNameMaxLength));
    public static readonly TextMessage NotFound = new("world_backup.not_found");
    public static readonly TextMessage RestoreConflict = new("world_backup.restore_conflict");
}
