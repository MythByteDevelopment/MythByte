using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MythByte.Domain.Entities;
using MythByte.Shared.Validation;

namespace MythByte.Infrastructure.Persistence.Configurations;

public static class UserConfiguration
{
    public const string NormalizedUsername = "NormalizedUsername";
    public const string NormalizedEmail = "NormalizedEmail";

    public static void Configure(this EntityTypeBuilder<User> builder)
    {
        builder.ToTable("Users");
        builder.HasKey(u => u.Id);
        builder.Property(u => u.Username).HasMaxLength(FieldLimits.UsernameMaxLength).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(FieldLimits.EmailMaxLength).IsRequired();
        builder.Property(u => u.HashedPassword).HasMaxLength(100).IsRequired();
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property<string>(NormalizedUsername).HasMaxLength(FieldLimits.UsernameMaxLength).IsRequired().HasComputedColumnSql("lower(\"Username\")", stored: true);
        builder.Property<string>(NormalizedEmail).HasMaxLength(FieldLimits.EmailMaxLength).IsRequired().HasComputedColumnSql("lower(\"Email\")", stored: true);
        builder.HasIndex(NormalizedUsername).IsUnique();
        builder.HasIndex(NormalizedEmail).IsUnique();
    }
}
