using System.ComponentModel.DataAnnotations;

namespace MythByte.API.Options;

public class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required]
    [MinLength(32)]
    public required string Key { get; init; }

    [Required]
    public required string Issuer { get; init; }

    [Range(5, 10080)]
    public required int ExpiryMinutes { get; init; }
}
