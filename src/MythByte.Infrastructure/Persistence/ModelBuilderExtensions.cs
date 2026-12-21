using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;

namespace MythByte.Infrastructure.Persistence;

public static class ModelBuilderExtensions
{
    public static ModelBuilder ApplySoftDeleteFilters(this ModelBuilder modelBuilder)
    {
        var entityTypes = modelBuilder.Model.GetEntityTypes()
            .Where(t => typeof(Entity).IsAssignableFrom(t.ClrType) && t.BaseType is null)
            .ToList();

        foreach (var entityType in entityTypes)
        {
            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var deletedAt = Expression.Property(parameter, nameof(Entity.DeletedAt));
            var notDeleted = Expression.Equal(deletedAt, Expression.Constant(null, typeof(DateTime?)));

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(notDeleted, parameter));
        }

        return modelBuilder;
    }
}
