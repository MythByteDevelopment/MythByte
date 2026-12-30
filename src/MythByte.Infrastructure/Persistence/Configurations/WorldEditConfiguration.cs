using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MythByte.Domain.Entities;
using MythByte.Shared.Validation;

namespace MythByte.Infrastructure.Persistence.Configurations;

public static class WorldEditConfiguration
{
    public static void Configure(this EntityTypeBuilder<WorldEdit> builder)
    {
        builder.ToTable("WorldEdits");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(FieldLimits.LiveNameMaxLength).IsRequired();
        builder.HasOne(e => e.Change).WithMany().HasForeignKey(e => e.ChangeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasQueryFilter(e => e.Change!.DeletedAt == null);
        builder.HasIndex(e => new { e.DocumentId, e.Kind, e.Y, e.X });
        builder.HasIndex(e => new { e.DocumentId, e.Kind, e.Number });
        builder.HasIndex(e => new { e.DocumentId, e.Sequence });
    }
}
