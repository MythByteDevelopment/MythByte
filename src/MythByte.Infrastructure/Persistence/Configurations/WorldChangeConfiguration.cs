using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MythByte.Domain.Entities;

namespace MythByte.Infrastructure.Persistence.Configurations;

public static class WorldChangeConfiguration
{
    public static void Configure(this EntityTypeBuilder<WorldChange> builder)
    {
        builder.ToTable("WorldChanges");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasOne<WorldDocument>().WithMany().HasForeignKey(c => c.DocumentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(c => c.User).WithMany().HasForeignKey(c => c.UserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(c => new { c.DocumentId, c.Sequence });
        builder.HasIndex(c => new { c.DocumentId, c.UserId, c.CreatedAt });
    }
}
