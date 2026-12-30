using System.Text.Json.Nodes;
using MythByte.Shared.World.Live;

namespace MythByte.Application.World.Live;

internal sealed class LiveTileLayer(JsonObject node, uint[] tiles)
{
    private readonly List<Guid> _editors = [Guid.Empty];
    private int[]? _sequences;
    private int[]? _lastEditors;

    public JsonObject Node { get; } = node;
    public uint[] Tiles { get; } = tiles;

    public IReadOnlyList<int> Apply(LiveTileEdit edit, IReadOnlyList<uint> values, int seenSequence, int sequence, Guid editorId, List<LiveTileChange> changes)
    {
        _sequences ??= new int[Tiles.Length];
        _lastEditors ??= new int[Tiles.Length];
        var editor = EditorIndex(editorId);
        var kept = new List<int>();
        var skipped = false;

        for (var run = 0; run < edit.Runs.Count; run += LiveTileEdit.RunLength)
        {
            var start = edit.Runs[run];
            var end = start + edit.Runs[run + 1];
            var tile = edit.Runs[run + 2];
            var value = tile == LiveTileEdit.Empty ? 0 : values[tile];
            var keptFrom = start;

            for (var index = start; index < end; index++)
            {
                if (edit.IsUndo && _sequences[index] > seenSequence && _lastEditors[index] != editor)
                {
                    AddRun(kept, keptFrom, index, tile);
                    keptFrom = index + 1;
                    skipped = true;
                    continue;
                }

                if (Tiles[index] != value)
                    changes.Add(new LiveTileChange(index, Tiles[index], value));
                Tiles[index] = value;
                _sequences[index] = sequence;
                _lastEditors[index] = editor;
            }

            AddRun(kept, keptFrom, end, tile);
        }

        return skipped ? kept : edit.Runs;
    }

    private static void AddRun(List<int> runs, int start, int end, int tile)
    {
        if (end > start)
            runs.AddRange([start, end - start, tile]);
    }

    private int EditorIndex(Guid editorId)
    {
        var index = _editors.IndexOf(editorId);
        if (index >= 0)
            return index;

        _editors.Add(editorId);
        return _editors.Count - 1;
    }
}
