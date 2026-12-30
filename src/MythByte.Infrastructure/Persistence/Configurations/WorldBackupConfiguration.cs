using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MythByte.Domain.Entities;
using MythByte.Shared.Validation;

namespace MythByte.Infrastructure.Persistence.Configurations;

public static class WorldBackupConfiguration
{
    public static void Configure(this EntityTypeBuilder<WorldBackup> builder)
    {
        builder.ToTable("WorldBackups");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.Reason).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(b => b.Name).HasMaxLength(FieldLimits.WorldBackupNameMaxLength);
        builder.HasOne(b => b.Creator).WithMany().HasForeignKey(b => b.CreatorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(b => b.Documents).WithOne().HasForeignKey(d => d.BackupId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(b => b.CreatedAt);
    }

    public static void Configure(this EntityTypeBuilder<WorldBackupDocument> builder)
    {
        builder.ToTable("WorldBackupDocuments");
        builder.HasKey(d => d.Id);
        builder.Property(d => d.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(d => d.Name).HasMaxLength(FieldLimits.WorldDocumentNameMaxLength).IsRequired();
        builder.Property(d => d.Content).IsRequired();
        builder.HasIndex(d => new { d.BackupId, d.DocumentId }).IsUnique();
    }
}
