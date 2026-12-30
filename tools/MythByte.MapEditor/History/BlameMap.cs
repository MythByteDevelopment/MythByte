using MythByte.Shared.World.History;

namespace MythByte.MapEditor.History;

public sealed class BlameMap
{
    private readonly int[] _people;
    private readonly int _width;
    private readonly WorldBlame _blame;

    public BlameMap(WorldBlame blame, int width, int height)
    {
        _blame = blame;
        _width = width;
        _people = new int[width * height];
        Array.Fill(_people, blame.Creator);
        for (var run = 0; run < blame.Runs.Count; run += WorldBlame.RunLength)
        {
            var (x, y, length, person) = (blame.Runs[run], blame.Runs[run + 1], blame.Runs[run + 2], blame.Runs[run + 3]);
            if (y < height && x + length <= width)
                Array.Fill(_people, person, y * width + x, length);
        }
    }

    public IReadOnlyList<WorldPerson> People => _blame.People;

    public int PersonAt(int x, int y) => _people[y * _width + x];

    public int PersonOf(int objectId) => _blame.Objects.TryGetValue(objectId, out var person) ? person : _blame.Creator;
}
