using MythByte.Domain.Entities;
using MythByte.Shared.Validation;

namespace MythByte.Application.World.Backups;

public sealed class WorldRestore
{
    private readonly Dictionary<WorldDocument, string> _names = [];
    private readonly HashSet<Guid> _changed = [];
    private readonly HashSet<Guid> _removed = [];

    public IReadOnlySet<Guid> Changed => _changed;
    public IReadOnlySet<Guid> Removed => _removed;
    public bool HasNewNames => _names.Count > 0;

    public static WorldRestore Everything(IReadOnlyList<WorldDocument> documents, IReadOnlyList<WorldBackupDocument> backup, Guid userId, DateTime now)
    {
        var restore = new WorldRestore();
        var wanted = backup.ToDictionary(d => d.DocumentId);
        var taken = backup.Select(d => (d.Kind, d.Name)).ToHashSet();
        var others = documents.Where(d => !wanted.ContainsKey(d.Id)).ToList();
        var used = taken.Concat(others.Select(d => (d.Kind, d.Name))).ToHashSet();

        foreach (var document in documents.Where(d => wanted.ContainsKey(d.Id)))
        {
            var stored = wanted[document.Id];
            restore.Replace(document, stored, userId);
            restore.Rename(document, stored.Name);
        }

        foreach (var document in others)
        {
            if (document.DeletedAt is null)
            {
                document.DeletedAt = now;
                restore._removed.Add(document.Id);
            }

            if (!taken.Contains((document.Kind, document.Name)))
                continue;

            var name = FreeName(document.Name, n => used.Contains((document.Kind, n)));
            used.Add((document.Kind, name));
            restore._names[document] = name;
        }

        return restore;
    }

    public static WorldRestore One(WorldDocument document, WorldBackupDocument stored, Guid userId)
    {
        var restore = new WorldRestore();
        restore.Replace(document, stored, userId);

        return restore;
    }

    public void UseTemporaryNames()
    {
        foreach (var document in _names.Keys)
            document.Name = Guid.NewGuid().ToString("N");
    }

    public void UseNewNames()
    {
        foreach (var (document, name) in _names)
            document.Name = name;
    }

    private void Replace(WorldDocument document, WorldBackupDocument stored, Guid userId)
    {
        if (document.DeletedAt is not null)
        {
            document.DeletedAt = null;
            _changed.Add(document.Id);
        }

        if (document.Content == stored.Content)
            return;

        document.Content = stored.Content;
        document.Version++;
        document.EditorId = userId;
        _changed.Add(document.Id);
    }

    private void Rename(WorldDocument document, string name)
    {
        if (document.Name == name)
            return;

        _names[document] = name;
        _changed.Add(document.Id);
    }

    private static string FreeName(string name, Func<string, bool> isUsed)
    {
        for (var number = 2; ; number++)
        {
            var suffix = $"_{number}";
            var candidate = name[..Math.Min(name.Length, FieldLimits.WorldDocumentNameMaxLength - suffix.Length)] + suffix;
            if (!isUsed(candidate))
                return candidate;
        }
    }
}
