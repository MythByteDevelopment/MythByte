using MythByte.Shared.Localization;
using MythByte.Shared.World.Notes;

namespace MythByte.Application.World.Notes;

public static class MapNoteValidation
{
    public static void Validate(this CreateMapNoteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        Check(MapNoteRules.TextProblem(request.Text) ?? MapNoteRules.AreaProblem(request.Area));
    }

    public static void Validate(this MapNoteTextRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        Check(MapNoteRules.TextProblem(request.Text));
    }

    public static void Validate(this MapNoteArea area) => Check(MapNoteRules.AreaProblem(area));

    private static void Check(TextMessage? problem)
    {
        if (problem is not null)
            throw TextErrors.Invalid(problem);
    }
}
