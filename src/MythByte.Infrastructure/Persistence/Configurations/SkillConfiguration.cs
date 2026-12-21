using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MythByte.Domain.Entities;
using MythByte.Shared.Validation;

namespace MythByte.Infrastructure.Persistence.Configurations;

public static class SkillConfiguration
{
    public static void Configure(this EntityTypeBuilder<Skill> builder)
    {
        builder.ToTable("Skills");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Key).HasMaxLength(FieldLimits.ContentKeyMaxLength).IsRequired();
        builder.Property(s => s.Name).HasMaxLength(FieldLimits.ContentNameMaxLength).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(FieldLimits.ContentDescriptionMaxLength).IsRequired();
        builder.Property(s => s.Effect).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasIndex(s => s.Key).IsUnique();
    }
}
