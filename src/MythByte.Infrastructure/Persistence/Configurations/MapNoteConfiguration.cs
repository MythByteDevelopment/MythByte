using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MythByte.Domain.Entities;
using MythByte.Shared.Validation;

namespace MythByte.Infrastructure.Persistence.Configurations;

public static class MapNoteConfiguration
{
    public static void Configure(this EntityTypeBuilder<MapNote> builder)
    {
        builder.ToTable("MapNotes");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Text).HasMaxLength(FieldLimits.MapNoteTextMaxLength).IsRequired();
        builder.Property(n => n.Version).IsConcurrencyToken();
        builder.HasOne(n => n.Map).WithMany().HasForeignKey(n => n.MapId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(n => n.Author).WithMany().HasForeignKey(n => n.AuthorId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(n => n.Assignee).WithMany().HasForeignKey(n => n.AssigneeId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(n => n.Resolver).WithMany().HasForeignKey(n => n.ResolverId).OnDelete(DeleteBehavior.Restrict);
    }
}
