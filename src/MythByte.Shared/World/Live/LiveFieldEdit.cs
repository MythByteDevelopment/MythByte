using System.Text.Json;

namespace MythByte.Shared.World.Live;

public sealed record LiveFieldEdit(string Name, JsonElement? Value, bool IsUndo, int Change = 0);
