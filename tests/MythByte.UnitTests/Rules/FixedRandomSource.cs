using MythByte.Rules.Randomness;

namespace MythByte.UnitTests.Rules;

public class FixedRandomSource(double nextDouble = 0, int next = 0) : IRandomSource
{
    public int NextCalls { get; private set; }

    public int NextDoubleCalls { get; private set; }

    public int Next(int minInclusive, int maxExclusive)
    {
        NextCalls++;

        return next;
    }

    public double NextDouble()
    {
        NextDoubleCalls++;

        return nextDouble;
    }
}
