namespace MythByte.Application.World.History;

public sealed record RevertPlan(IReadOnlyList<RevertedValue> Values, int Newer, IReadOnlyList<string> NewerBy);
