using MythByte.Shared.Localization;
using MythByte.Shared.World.Backups;

namespace MythByte.Application.World.Backups;

public static class WorldBackupValidation
{
    public static void Validate(this CreateWorldBackupRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (WorldBackupRules.NameProblem(request.Name) is { } problem)
            throw TextErrors.Invalid(problem);
    }
}
