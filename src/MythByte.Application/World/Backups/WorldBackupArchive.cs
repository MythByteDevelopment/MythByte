using System.IO.Compression;
using System.Text.Json.Nodes;
using MythByte.Domain.Entities;
using MythByte.Domain.Enums;
using MythByte.Shared.Maps;

namespace MythByte.Application.World.Backups;

public static class WorldBackupArchive
{
    private static readonly string[] PathFields = ["source", "image"];

    public static byte[] Write(WorldBackup backup)
    {
        using var stream = new MemoryStream();
        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            foreach (var document in backup.Documents.OrderBy(d => d.Kind).ThenBy(d => d.Name, StringComparer.Ordinal))
            {
                var entry = archive.CreateEntry(PathOf(document));
                entry.LastWriteTime = new DateTimeOffset(backup.CreatedAt);
                using var writer = new StreamWriter(entry.Open());
                writer.Write(document.Kind == WorldDocumentKind.Map ? WithPathsFromFolder(document) : document.Content);
            }
        }

        return stream.ToArray();
    }

    private static string PathOf(WorldBackupDocument document) => document.Kind switch
    {
        WorldDocumentKind.Map => $"Maps/{document.Name}{ServerMapFormat.Extension}",
        WorldDocumentKind.Quest => $"Quests/{document.Name}.json",
        WorldDocumentKind.Dialog => $"Dialogs/{document.Name}.json",
        _ => throw new ArgumentOutOfRangeException(nameof(document), document.Kind, null)
    };

    private static string WithPathsFromFolder(WorldBackupDocument document)
    {
        var depth = document.Name.Count(c => c == '/');
        if (depth == 0 || JsonNode.Parse(document.Content) is not JsonObject map || map["tilesets"] is not JsonArray tilesets)
            return document.Content;

        var up = string.Concat(Enumerable.Repeat("../", depth));
        foreach (var tileset in tilesets.OfType<JsonObject>())
        {
            foreach (var field in PathFields)
            {
                if (tileset[field] is JsonValue value && value.TryGetValue<string>(out var path))
                    tileset[field] = up + path;
            }
        }

        return TiledJsonWriter.Write(map);
    }
}
