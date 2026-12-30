using System.Globalization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MythByte.Application.World.Live;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.Localization;
using MythByte.Shared.World;
using MythByte.Shared.World.Backups;

namespace MythByte.Application.World.Backups;

public class WorldBackupService(
    IWorldBackupRepository backups,
    IWorldDocumentRepository documents,
    ILiveWorld live,
    IOptions<WorldBackupOptions> options,
    TimeProvider timeProvider,
    ILogger<WorldBackupService> logger) : IWorldBackupService
{
    public async Task<List<WorldBackupSummary>> ListAsync() => (await backups.ListAsync()).Select(b => b.ToSummary()).ToList();

    public async Task<WorldBackupResponse> GetAsync(Guid id) => (await InfoOfAsync(id)).ToResponse(await backups.ListDocumentsAsync(id));

    public async Task<WorldBackupDocumentResponse> GetDocumentAsync(Guid id, Guid documentId) => (await FindDocumentAsync(id, documentId)).ToResponse();

    public async Task<WorldBackupFile> DownloadAsync(Guid id)
    {
        var backup = await FindAsync(id);

        return new WorldBackupFile($"mythbyte-maps-{backup.CreatedAt.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.zip", WorldBackupArchive.Write(backup));
    }

    public async Task<WorldBackupSummary> CreateAsync(Guid userId, CreateWorldBackupRequest request)
    {
        request.Validate();
        await live.SaveAllAsync();

        var backup = new WorldBackup { Reason = WorldBackupReason.Named, Name = request.Name.Trim(), CreatorId = userId };
        await backups.TakeAsync(backup);
        logger.LogInformation("Backup {BackupId} made by account {UserId}", backup.Id, userId);

        return (await InfoOfAsync(backup.Id)).ToSummary();
    }

    public async Task RestoreAsync(Guid userId, string userName, Guid id)
    {
        await InfoOfAsync(id);

        await live.RestoreAsync(null, () => StoreAsync(userId, async () =>
        {
            var backup = await FindAsync(id);

            return WorldRestore.Everything(await documents.GetAllWithDeletedAsync(), backup.Documents, userId, timeProvider.GetUtcNow().UtcDateTime);
        }), userName);

        logger.LogInformation("Backup {BackupId} restored by account {UserId}", id, userId);
    }

    public async Task<WorldDocumentSummary> RestoreDocumentAsync(Guid userId, string userName, Guid id, Guid documentId)
    {
        await FindDocumentAsync(id, documentId);
        await live.SaveAllAsync();

        await live.RestoreAsync(documentId, () => StoreAsync(userId, async () =>
        {
            var stored = await FindDocumentAsync(id, documentId);
            var document = await documents.FindAsync(stored.Kind, documentId)
                ?? await documents.FindAsync(stored.Kind, documentId, true)
                ?? throw TextErrors.NotFound(WorldDocumentMessages.NotFound);

            return WorldRestore.One(document, stored, userId);
        }), userName);

        logger.LogInformation("Document {DocumentId} of backup {BackupId} restored by account {UserId}", documentId, id, userId);

        return (await documents.GetInfoAsync(documentId) ?? throw TextErrors.NotFound(WorldDocumentMessages.NotFound)).ToSummary();
    }

    public async Task DeleteAsync(Guid userId, Guid id)
    {
        if (!await backups.DeleteAsync(id))
            throw TextErrors.NotFound(WorldBackupMessages.NotFound);

        logger.LogInformation("Backup {BackupId} deleted by account {UserId}", id, userId);
    }

    public async Task MakeDailyAsync(DateTime moment)
    {
        if (await backups.HasDailySinceAsync(moment))
            return;

        await live.SaveChangesAsync(false);
        if (!await backups.HasChangesSinceNewestAsync())
            return;

        var backup = new WorldBackup { Reason = WorldBackupReason.Daily };
        await backups.TakeAsync(backup);
        logger.LogInformation("Daily backup {BackupId} made", backup.Id);
    }

    public async Task DeleteExpiredAsync()
    {
        var count = await backups.DeleteOlderAsync(StartOf(options.Value.KeepAutomaticDays), StartOf(options.Value.KeepNamedDays));
        if (count > 0)
            logger.LogInformation("{Count} old backups deleted", count);
    }

    private async Task<WorldRestore> StoreAsync(Guid userId, Func<Task<WorldRestore>> prepare)
    {
        WorldRestore? restore = null;
        var stored = await backups.TryInTransactionAsync(async () =>
        {
            await backups.TakeAsync(new WorldBackup { Reason = WorldBackupReason.BeforeRestore, CreatorId = userId });
            restore = await prepare();
            if (restore.HasNewNames)
            {
                restore.UseTemporaryNames();
                await documents.SaveAsync();
                restore.UseNewNames();
            }

            await documents.SaveAsync();
        });

        return stored ? restore! : throw TextErrors.Conflict(WorldBackupMessages.RestoreConflict);
    }

    private DateTime? StartOf(int days) => days == 0 ? null : timeProvider.GetUtcNow().UtcDateTime.AddDays(-days);

    private async Task<WorldBackupInfo> InfoOfAsync(Guid id) =>
        await backups.GetInfoAsync(id) ?? throw TextErrors.NotFound(WorldBackupMessages.NotFound);

    private async Task<WorldBackup> FindAsync(Guid id) =>
        await backups.GetWithContentAsync(id) ?? throw TextErrors.NotFound(WorldBackupMessages.NotFound);

    private async Task<WorldBackupDocument> FindDocumentAsync(Guid id, Guid documentId) =>
        await backups.FindDocumentAsync(id, documentId) ?? throw TextErrors.NotFound(WorldBackupMessages.NotFound);
}
