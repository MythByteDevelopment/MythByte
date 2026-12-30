namespace MythByte.Application.World.Live;

public sealed class LastEdits<TKey> where TKey : notnull
{
    private readonly Dictionary<TKey, (int Sequence, Guid Editor)> _edits = [];

    public bool Accepts(TKey key, bool isUndo, int seenSequence, Guid editor) =>
        !isUndo || !_edits.TryGetValue(key, out var last) || last.Editor == editor || last.Sequence <= seenSequence;

    public void Set(TKey key, int sequence, Guid editor) => _edits[key] = (sequence, editor);
}
