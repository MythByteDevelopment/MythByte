using Microsoft.Extensions.Logging;
using MythByte.Application.World.Live;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Domain.Repositories;
using MythByte.Shared.Localization;
using MythByte.Shared.World;

namespace MythByte.Application.World;

public class WorldDocumentService(IWorldDocumentRepository documents, IWorldHistoryRepository history, ILiveWorld live, ILogger<WorldDocumentService> logger) : IWorldDocumentService
{
    private const string UnknownEditor = "Someone";

    public async Task<List<WorldDocumentSummary>> ListAsync(WorldDocumentType type, bool deleted)
    {
        type.Validate();

        return (await documents.ListAsync(type.ToKind(), deleted)).Select(d => d.ToSummary()).ToList();
    }

    public async Task<WorldDocumentResponse> GetAsync(WorldDocumentType type, Guid id)
    {
        type.Validate();
        await live.SaveAsync(id);

        var document = await FindAsync(type, id);
        var summary = await SummaryOfAsync(id);

        return new WorldDocumentResponse
        {
            Id = document.Id,
            Name = document.Name,
            Version = document.Version,
            UpdatedAt = document.UpdatedAt,
            UpdatedBy = summary.UpdatedBy,
            Content = document.Content
        };
    }

    public async Task<WorldDocumentSummary> CreateAsync(Guid userId, WorldDocumentType type, CreateWorldDocumentRequest request)
    {
        request.Validate(type);
        await RequireFreeNameAsync(type, request.Name);

        var document = new WorldDocument
        {
            Id = Guid.NewGuid(),
            Kind = type.ToKind(),
            Name = request.Name,
            Content = request.Content,
            EditorId = userId
        };
        history.Add([new WorldChange { DocumentId = document.Id, UserId = userId, Kind = WorldChangeKind.Created, Sequence = document.Version }], []);
        await documents.AddAsync(document);
        logger.LogInformation("{Type} {DocumentId} created by account {UserId}", type, document.Id, userId);

        return await SummaryOfAsync(document.Id);
    }

    public async Task<WorldDocumentSummary> RenameAsync(string userName, WorldDocumentType type, Guid id, RenameWorldDocumentRequest request)
    {
        request.Validate(type);

        await live.RenameAsync(id, () => StoreNameAsync(type, id, request.Name), userName);

        return await SummaryOfAsync(id);
    }

    public async Task DeleteAsync(Guid userId, string userName, WorldDocumentType type, Guid id)
    {
        type.Validate();

        await live.DeleteAsync(id, () => StoreDeletedAsync(type, id), userName);

        logger.LogInformation("{Type} {DocumentId} deleted by account {UserId}", type, id, userId);
    }

    public async Task<WorldDocumentSummary> RestoreAsync(WorldDocumentType type, Guid id)
    {
        type.Validate();

        var document = await FindAsync(type, id, deleted: true);
        document.DeletedAt = null;

        if (!await documents.TrySaveAsync())
            throw await ConflictAsync(id);

        return await SummaryOfAsync(id);
    }

    private async Task<string> StoreNameAsync(WorldDocumentType type, Guid id, string name)
    {
        var document = await FindAsync(type, id);
        if (document.Name == name)
            return name;

        await RequireFreeNameAsync(type, name);
        document.Name = name;

        return await documents.TrySaveAsync() ? name : throw await ConflictAsync(id);
    }

    private async Task StoreDeletedAsync(WorldDocumentType type, Guid id)
    {
        var document = await FindAsync(type, id);
        if (!await documents.TryDeleteAsync(document))
            throw await ConflictAsync(id);
    }

    private async Task<WorldDocument> FindAsync(WorldDocumentType type, Guid id, bool deleted = false) =>
        await documents.FindAsync(type.ToKind(), id, deleted) ?? throw TextErrors.NotFound(WorldDocumentMessages.NotFound);

    private async Task<WorldDocumentSummary> SummaryOfAsync(Guid id) =>
        (await documents.GetInfoAsync(id) ?? throw TextErrors.NotFound(WorldDocumentMessages.NotFound)).ToSummary();

    private async Task<Exception> ConflictAsync(Guid id)
    {
        var info = await documents.GetInfoAsync(id);

        return info is null or { IsDeleted: true }
            ? TextErrors.NotFound(WorldDocumentMessages.NotFound)
            : TextErrors.Conflict(WorldDocumentMessages.Conflict(info.EditorName ?? UnknownEditor, info.Name));
    }

    private async Task RequireFreeNameAsync(WorldDocumentType type, string name)
    {
        if (await documents.FindNameAsync(type.ToKind(), name) is not { } existing)
            return;

        throw TextErrors.Invalid(existing.IsDeleted ? WorldDocumentMessages.NameDeleted(name) : WorldDocumentMessages.NameTaken(name));
    }
}
