using System.ComponentModel.DataAnnotations;

namespace MythByte.Application.Accounts;

public class LoginLockoutOptions
{
    public const string SectionName = "LoginLockout";

    [Range(1, 100)]
    public required int MaxFailures { get; init; }

    [Range(1, 1440)]
    public required int WindowMinutes { get; init; }

    [Range(1, 1440)]
    public required int LockoutMinutes { get; init; }

    [Range(1, 10000)]
    public required int IpPermitLimit { get; init; }

    [Range(1, 3600)]
    public required int IpWindowSeconds { get; init; }
}
