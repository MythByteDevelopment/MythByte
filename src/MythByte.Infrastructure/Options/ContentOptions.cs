using System.ComponentModel.DataAnnotations;

namespace MythByte.Infrastructure.Options;

public class ContentOptions
{
    public const string SectionName = "Content";

    [Required]
    public string Directory { get; init; } = "Content";
}
