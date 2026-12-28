using System.Globalization;
using System.Text.RegularExpressions;

namespace MythByte.Launcher.Distribution;

public sealed partial record SemanticVersion(int Major, int Minor, int Patch, string PreRelease = "") : IComparable<SemanticVersion>
{
    public static SemanticVersion? Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;

        var match = Pattern().Match(text.Trim());
        if (!match.Success
            || !TryNumber(match.Groups[1].Value, out var major)
            || !TryNumber(match.Groups[2].Value, out var minor)
            || !TryNumber(match.Groups[3].Value, out var patch))
            return null;

        return new SemanticVersion(major, minor, patch, match.Groups[4].Value);
    }

    public int CompareTo(SemanticVersion? other)
    {
        if (other is null)
            return 1;

        var numbers = (Major, Minor, Patch).CompareTo((other.Major, other.Minor, other.Patch));
        if (numbers != 0)
            return numbers;

        if (PreRelease.Length == 0 || other.PreRelease.Length == 0)
            return other.PreRelease.Length.CompareTo(PreRelease.Length);

        return ComparePreRelease(PreRelease.Split('.'), other.PreRelease.Split('.'));
    }

    public override string ToString() => PreRelease.Length == 0 ? $"{Major}.{Minor}.{Patch}" : $"{Major}.{Minor}.{Patch}-{PreRelease}";

    private static int ComparePreRelease(string[] left, string[] right)
    {
        for (var index = 0; index < Math.Min(left.Length, right.Length); index++)
        {
            var leftIsNumber = TryNumber(left[index], out var leftNumber);
            var rightIsNumber = TryNumber(right[index], out var rightNumber);

            var result = (leftIsNumber, rightIsNumber) switch
            {
                (true, true) => leftNumber.CompareTo(rightNumber),
                (true, false) => -1,
                (false, true) => 1,
                _ => string.CompareOrdinal(left[index], right[index])
            };

            if (result != 0)
                return result;
        }

        return left.Length.CompareTo(right.Length);
    }

    private static bool TryNumber(string text, out int number) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out number);

    [GeneratedRegex(@"^v?(\d+)\.(\d+)\.(\d+)(?:-([0-9A-Za-z.-]+))?(?:\+[0-9A-Za-z.-]+)?$")]
    private static partial Regex Pattern();
}
