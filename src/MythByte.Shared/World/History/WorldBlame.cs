namespace MythByte.Shared.World.History;

public class WorldBlame
{
    public const int RunLength = 4;
    public const int Unknown = -1;

    public required List<WorldPerson> People { get; init; }
    public required int Creator { get; init; }
    public required List<int> Runs { get; init; }
    public required Dictionary<int, int> Objects { get; init; }
}
