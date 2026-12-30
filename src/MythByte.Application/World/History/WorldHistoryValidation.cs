using MythByte.Shared.Localization;
using MythByte.Shared.Validation;
using MythByte.Shared.World;
using MythByte.Shared.World.History;

namespace MythByte.Application.World.History;

public static class WorldHistoryValidation
{
    public static void Validate(this WorldHistoryQuery query)
    {
        ValidateSelection(query);
        if (query.Skip < 0)
            throw TextErrors.Invalid(WorldDocumentMessages.HistoryInvalid);
    }

    public static void Validate(this WorldRevertRequest request)
    {
        ValidateSelection(request);
        if (request is { ChangeId: null, UserId: null, From: null, X: null })
            throw TextErrors.Invalid(WorldDocumentMessages.RevertTooWide);
    }

    private static void ValidateSelection(WorldHistorySelection selection)
    {
        ArgumentNullException.ThrowIfNull(selection);

        int?[] area = [selection.X, selection.Y, selection.Width, selection.Height];
        var valid = (area.All(a => a is null) || area.All(a => a is >= 0 and <= WorldDocumentRules.MaxMapSize))
            && selection.Width is not 0 && selection.Height is not 0
            && (selection.From is null || selection.To is null || selection.From < selection.To)
            && selection.Layer is not { Length: 0 or > FieldLimits.LiveNameMaxLength };

        if (!valid)
            throw TextErrors.Invalid(WorldDocumentMessages.HistoryInvalid);
    }
}
