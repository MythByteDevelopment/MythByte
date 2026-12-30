using Microsoft.Extensions.Logging;
using MythByte.Domain.Entities;
using MythByte.Domain.Repositories;
using MythByte.Shared.Localization;
using MythByte.Shared.World;

namespace MythByte.Application.World;

public class WorldDocumentService(IWorldDocumentRepository documents, ILogger<WorldDocumentService> logger) : IWorldDocumentService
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
            Kind = type.ToKind(),
            Name = request.Name,
            Content = request.Content,
            EditorId = userId
        };
        await documents.AddAsync(document);
        logger.LogInformation("{Type} {DocumentId} created by account {UserId}", type, document.Id, userId);

        return await SummaryOfAsync(document.Id);
    }

    public async Task<WorldDocumentSummary> SaveAsync(Guid userId, WorldDocumentType type, Guid id, SaveWorldDocumentRequest request)
    {
        request.Validate(type);

        var document = await FindAsync(type, id);
        if (document.Version != request.Version)
            throw await ConflictAsync(id);

        document.Content = request.Content;
        document.EditorId = userId;
        document.Version++;

        if (!await documents.TrySaveAsync())
            throw await ConflictAsync(id);

        return await SummaryOfAsync(id);
    }

    public async Task<WorldDocumentSummary> RenameAsync(WorldDocumentType type, Guid id, RenameWorldDocumentRequest request)
    {
        request.Validate(type);

        var document = await FindAsync(type, id);
        if (document.Name == request.Name)
            return await SummaryOfAsync(id);

        await RequireFreeNameAsync(type, request.Name);
        document.Name = request.Name;

        if (!await documents.TrySaveAsync())
            throw await ConflictAsync(id);

        return await SummaryOfAsync(id);
    }

    public async Task DeleteAsync(Guid userId, WorldDocumentType type, Guid id)
    {
        type.Validate();

        var document = await FindAsync(type, id);
        if (!await documents.TryDeleteAsync(document))
            throw await ConflictAsync(id);

        logger.LogInformation("{Type} {DocumentId} deleted by account {UserId}", type, document.Id, userId);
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
