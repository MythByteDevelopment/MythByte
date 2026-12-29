using MythByte.Shared.Localization;
using MythByte.Shared.World;

namespace MythByte.Application.World;

public static class WorldDocumentValidation
{
    public static void Validate(this WorldDocumentType type)
    {
        if (!Enum.IsDefined(type))
            throw TextErrors.Invalid(WorldDocumentMessages.TypeInvalid);
    }

    public static void Validate(this CreateWorldDocumentRequest request, WorldDocumentType type)
    {
        ArgumentNullException.ThrowIfNull(request);
        type.Validate();

        Check(WorldDocumentRules.NameProblem(request.Name) ?? WorldDocumentRules.ContentProblem(type, request.Content));
    }

    public static void Validate(this SaveWorldDocumentRequest request, WorldDocumentType type)
    {
        ArgumentNullException.ThrowIfNull(request);
        type.Validate();

        Check(WorldDocumentRules.ContentProblem(type, request.Content));
    }

    public static void Validate(this RenameWorldDocumentRequest request, WorldDocumentType type)
    {
        ArgumentNullException.ThrowIfNull(request);
        type.Validate();

        Check(WorldDocumentRules.NameProblem(request.Name));
    }

    private static void Check(TextMessage? problem)
    {
        if (problem is not null)
            throw TextErrors.Invalid(problem);
    }
}
