using MythByte.Domain.Enums;

namespace MythByte.Application.World.History;

public sealed record RevertedValue(WorldEditKind Kind, string Name, int Number, int X, int Y, object? Value);
