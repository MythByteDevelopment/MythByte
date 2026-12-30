using System.Text.Json;

namespace MythByte.Shared.World.Live;

public sealed record LiveNodeEdit(string Id, JsonElement? Node, bool IsUndo, int Change = 0);
