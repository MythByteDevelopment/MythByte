namespace MythByte.MapEditor.Documents;

public class EditHistory(int limit)
{
    private readonly LinkedList<Entry> _undo = [];
    private readonly Stack<Entry> _redo = [];
    private int _lastState;
    private int _currentState;
    private int _savedState;

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public bool IsDirty => _currentState != _savedState;
    public int State => _currentState;

    public void Add(IMapEdit edit)
    {
        var entry = new Entry(edit, _currentState, ++_lastState);
        _undo.AddLast(entry);
        _redo.Clear();
        _currentState = entry.After;

        if (_undo.Count > limit)
            _undo.RemoveFirst();
    }

    public void Undo(MapDocument document)
    {
        if (_undo.Last?.Value is not { } entry)
            return;

        entry.Edit.Revert(document);
        _undo.RemoveLast();
        _redo.Push(entry);
        _currentState = entry.Before;
    }

    public void Redo(MapDocument document)
    {
        if (!_redo.TryPop(out var entry))
            return;

        entry.Edit.Apply(document);
        _undo.AddLast(entry);
        _currentState = entry.After;
    }

    public void MarkSaved() => _savedState = _currentState;

    public void MarkUnsaved() => _savedState = -1;

    private sealed record Entry(IMapEdit Edit, int Before, int After);
}
