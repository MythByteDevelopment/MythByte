using System.ComponentModel.DataAnnotations;
using MythByte.Shared.Localization;

namespace MythByte.Client.Options;

public class ClientOptions
{
    public const string SectionName = "Client";

    [Range(320, 7680)]
    public required int WindowWidth { get; init; }

    [Range(180, 4320)]
    public required int WindowHeight { get; init; }

    public required bool Fullscreen { get; init; }

    [Range(30, 240)]
    public required int TargetFramesPerSecond { get; init; }

    [Required]
    public string Language { get; init; } = LanguageCatalog.English;

    [Required]
    public required string StartMap { get; init; }

    [Required]
    [Url]
    public required string ApiBaseUrl { get; init; }

    [Range(1, 120)]
    public required int ApiTimeoutSeconds { get; init; }

    [Required]
    public required string GameServerHost { get; init; }

    [Range(1, 65535)]
    public required int GameServerPort { get; init; }

    [Range(1, 60)]
    public required int ConnectTimeoutSeconds { get; init; }

    [Range(1000, 120000)]
    public required int DisconnectTimeoutMilliseconds { get; init; }
}
