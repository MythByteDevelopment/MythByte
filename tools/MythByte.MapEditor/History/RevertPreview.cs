using MythByte.MapEditor.Documents;
using MythByte.Shared.World.History;

namespace MythByte.MapEditor.History;

public sealed record RevertPreview(
    WorldRevertRequest Request,
    IReadOnlyList<(EditKey Key, object? Value)> Changes,
    int Newer,
    IReadOnlyList<string> NewerBy);
