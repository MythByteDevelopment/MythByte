using System.Text.RegularExpressions;

namespace MythByte.Shared.Localization;

public static partial class TextKeyRules
{
    [GeneratedRegex(@"^[a-z][a-z0-9_]*(\.[a-z0-9_]+)+$")]
    public static partial Regex KeyPattern();
}
