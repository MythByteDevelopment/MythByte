using Microsoft.Extensions.Logging.Abstractions;
using MythByte.Client.Localization;
using MythByte.Shared.Localization;

namespace MythByte.UnitTests.Client;

public static class TestTexts
{
    public static ILocalizer English { get; } = new Localizer(LanguageCatalog.Load(), LanguageCatalog.English, NullLogger<Localizer>.Instance);
}
