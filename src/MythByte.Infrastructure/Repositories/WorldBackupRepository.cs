using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Infrastructure.Persistence;

namespace MythByte.Infrastructure.Repositories;

public class WorldBackupRepository(MythByteDbContext context) : IWorldBackupRepository
{
    public Task<List<WorldBackupInfo>> ListAsync() => Infos(_ => true).ToListAsync();

    public Task<WorldBackupInfo?> GetInfoAsync(Guid id) => Infos(b => b.Id == id).FirstOrDefaultAsync();

    public Task<List<WorldBackupDocumentInfo>> ListDocumentsAsync(Guid id) =>
        context.WorldBackupDocuments
            .Where(d => d.BackupId == id)
            .OrderBy(d => d.Name)
            .Select(d => new WorldBackupDocumentInfo(d.DocumentId, d.Kind, d.Name, d.Version))
            .ToListAsync();

    public Task<WorldBackupDocument?> FindDocumentAsync(Guid id, Guid documentId) =>
        context.WorldBackupDocuments.AsNoTracking().FirstOrDefaultAsync(d => d.BackupId == id && d.DocumentId == documentId);

    public Task<WorldBackup?> GetWithContentAsync(Guid id) =>
        context.WorldBackups.AsNoTracking().Include(b => b.Documents).AsSingleQuery().FirstOrDefaultAsync(b => b.Id == id);

    public Task<bool> HasDailySinceAsync(DateTime moment) =>
        context.WorldBackups.AnyAsync(b => b.Reason == WorldBackupReason.Daily && b.CreatedAt >= moment);

    public async Task<bool> HasChangesSinceNewestAsync()
    {
        var current = await context.WorldDocuments
            .Select(d => new WorldBackupDocumentInfo(d.Id, d.Kind, d.Name, d.Version))
            .ToListAsync();
        if (await NewestIdAsync() is not { } newest)
            return current.Count > 0;

        return !current.ToHashSet().SetEquals(await ListDocumentsAsync(newest));
    }

    public async Task TakeAsync(WorldBackup backup)
    {
        backup.Documents = await context.WorldDocuments
            .AsNoTracking()
            .Select(d => new WorldBackupDocument { DocumentId = d.Id, Kind = d.Kind, Name = d.Name, Content = d.Content, Version = d.Version })
            .ToListAsync();
        context.WorldBackups.Add(backup);
        await context.SaveChangesAsync();
    }

    public async Task<bool> DeleteAsync(Guid id) => await context.WorldBackups.Where(b => b.Id == id).ExecuteDeleteAsync() > 0;

    public async Task<int> DeleteOlderAsync(DateTime? automaticBefore, DateTime? namedBefore)
    {
        var newest = await NewestIdAsync();

        return await context.WorldBackups
            .Where(b => b.Id != newest && (b.Reason == WorldBackupReason.Named ? b.CreatedAt < namedBefore : b.CreatedAt < automaticBefore))
            .ExecuteDeleteAsync();
    }

    public async Task<bool> TryInTransactionAsync(Func<Task> work)
    {
        try
        {
            await context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                context.ChangeTracker.Clear();
                await using var transaction = await context.Database.BeginTransactionAsync();
                await work();
                await transaction.CommitAsync();
            });

            return true;
        }
        catch (DbUpdateException)
        {
            return false;
        }
    }

    private async Task<Guid?> NewestIdAsync() =>
        await context.WorldBackups.OrderByDescending(b => b.CreatedAt).Select(b => (Guid?)b.Id).FirstOrDefaultAsync();

    private IQueryable<WorldBackupInfo> Infos(Expression<Func<WorldBackup, bool>> filter) =>
        context.WorldBackups
            .Where(filter)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new WorldBackupInfo(b.Id, b.CreatedAt, b.Reason, b.Name, b.Creator == null ? null : b.Creator.Username, b.Documents.Count));
}
