using Microsoft.Extensions.Logging.Abstractions;
using MythByte.Client.Localization;
using MythByte.Client.Options;
using MythByte.Shared.Localization;

namespace MythByte.UnitTests.Client;

public static class TestTexts
{
    public static ILocalizer English { get; } = new Localizer(LanguageCatalog.Load(), Options(), NullLogger<Localizer>.Instance);

    public static Microsoft.Extensions.Options.IOptions<ClientOptions> Options(string language = "en") =>
        Microsoft.Extensions.Options.Options.Create(new ClientOptions
        {
            WindowWidth = 1280,
            WindowHeight = 720,
            Fullscreen = false,
            TargetFramesPerSecond = 60,
            Language = language,
            StartMap = "Content/Maps/test.tmj",
            ApiBaseUrl = "https://localhost:7390/",
            ApiTimeoutSeconds = 15
        });
}
