using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MythByte.Domain.Entities;
using MythByte.Shared.Validation;

namespace MythByte.Infrastructure.Persistence.Configurations;

public static class MapNoteReplyConfiguration
{
    public static void Configure(this EntityTypeBuilder<MapNoteReply> builder)
    {
        builder.ToTable("MapNoteReplies");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Text).HasMaxLength(FieldLimits.MapNoteTextMaxLength).IsRequired();
        builder.HasOne(r => r.Note).WithMany(n => n.Replies).HasForeignKey(r => r.NoteId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(r => r.Author).WithMany().HasForeignKey(r => r.AuthorId).OnDelete(DeleteBehavior.Restrict);
    }
}
