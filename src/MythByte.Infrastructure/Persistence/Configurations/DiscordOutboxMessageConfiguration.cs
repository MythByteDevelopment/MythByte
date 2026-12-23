using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MythByte.Domain.Entities;
using MythByte.Shared.Validation;

namespace MythByte.Infrastructure.Persistence.Configurations;

public static class DiscordOutboxMessageConfiguration
{
    public static void Configure(this EntityTypeBuilder<DiscordOutboxMessage> builder)
    {
        builder.ToTable("DiscordOutbox");
        builder.HasKey(m => m.Id);
        builder.Property(m => m.Type).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(m => m.ChannelKey).HasMaxLength(FieldLimits.DiscordChannelKeyMaxLength).IsRequired();
        builder.Property(m => m.Title).HasMaxLength(FieldLimits.DiscordTitleMaxLength).IsRequired();
        builder.Property(m => m.Text).HasMaxLength(FieldLimits.DiscordTextMaxLength).IsRequired();
        builder.Property(m => m.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(m => m.LastError).HasMaxLength(FieldLimits.DiscordErrorMaxLength);
        builder.OwnsMany(m => m.Fields, fields => fields.ToJson());
        builder.HasIndex(m => new { m.Status, m.NextAttemptAt });
    }
}
