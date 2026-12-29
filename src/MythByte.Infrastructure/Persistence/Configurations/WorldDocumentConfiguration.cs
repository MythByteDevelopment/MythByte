using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MythByte.Domain.Entities;
using MythByte.Shared.Validation;

namespace MythByte.Infrastructure.Persistence.Configurations;

public static class WorldDocumentConfiguration
{
    public static void Configure(this EntityTypeBuilder<WorldDocument> builder)
    {
        builder.ToTable("WorldDocuments");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(d => d.Name).HasMaxLength(FieldLimits.WorldDocumentNameMaxLength).IsRequired();
        builder.Property(d => d.Content).IsRequired();
        builder.Property(d => d.Version).IsConcurrencyToken();
        builder.HasOne(d => d.Editor).WithMany().HasForeignKey(d => d.EditorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(d => new { d.Kind, d.Name }).IsUnique();
    }
}
