using System.ComponentModel.DataAnnotations;

namespace MythByte.Infrastructure.Options;

public class DatabaseOptions
{
    public const string SectionName = "Database";

    [Required]
    public required string ConnectionString { get; init; }

    public bool MigrateOnStartup { get; init; } = true;

    public bool SeedDemoData { get; init; }
}
