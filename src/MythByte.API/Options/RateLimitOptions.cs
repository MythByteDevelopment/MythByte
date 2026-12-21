using System.ComponentModel.DataAnnotations;

namespace MythByte.API.Options;

public class RateLimitOptions
{
    public const string SectionName = "RateLimit";

    [Range(1, 10000)]
    public required int PermitLimit { get; init; }

    [Range(1, 3600)]
    public required int WindowSeconds { get; init; }
}
