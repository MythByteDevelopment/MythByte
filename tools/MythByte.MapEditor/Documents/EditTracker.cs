namespace MythByte.MapEditor.Documents;

public sealed class EditTracker(IEditTarget target, int undoSteps)
{
    private readonly Dictionary<EditKey, int> _stamps = [];
    private readonly Dictionary<EditKey, PendingEdit> _waiting = [];
    private readonly Queue<(int Sequence, List<EditKey> Keys)> _unsaved = [];
    private readonly Dictionary<int, EditStep> _steps = [];
    private readonly LinkedList<EditStep> _undo = [];
    private readonly Stack<EditStep> _redo = [];
    private Dictionary<EditKey, PendingEdit> _sending = [];
    private EditStep? _open;
    private int _lastStep;
    private int _change;
    private bool _reverts;

    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;
    public bool IsOpen => _open is not null;
    public bool HasWaiting => _waiting.Count > 0;
    public bool HasPending => _waiting.Count > 0 || _sending.Count > 0;
    public int PendingCount => _waiting.Count + _sending.Keys.Count(k => !_waiting.ContainsKey(k));

    public void Begin(bool reverts = false)
    {
        if (IsOpen)
            throw new InvalidOperationException("An edit is already being made.");

        _open = new EditStep(++_lastStep);
        _change = _lastStep;
        _reverts = reverts;
    }

    public void Write(EditKey key, object? value)
    {
        var step = _open ?? throw new InvalidOperationException("Start an edit before changing the map.");
        var before = target.Get(key);
        var stamp = StampOf(key);

        if (stamp == step.Id && step.Changes.TryGetValue(key, out var change))
            change.After = value;
        else
            step.Changes[key] = new EditChange { Before = before, StampBefore = stamp, After = value };

        _steps[step.Id] = step;
        Show(key, value, step.Id);

        if (_waiting.TryGetValue(key, out var waiting))
        {
            waiting.Value = value;
            waiting.IsUndo = false;
            waiting.Change = _change;
        }
        else
        {
            _waiting[key] = new PendingEdit { Value = value, ServerValue = ServerValueOf(key, before), StampBelow = stamp, IsUndo = _reverts, Change = _change };
        }
    }

    public bool End()
    {
        if (_open is not { } step)
            return false;

        _open = null;
        if (step.Changes.Count == 0)
            return false;

        foreach (var undone in _redo)
            _steps.Remove(undone.Id);
        _redo.Clear();
        _undo.AddLast(step);
        if (_undo.Count > undoSteps)
        {
            _steps.Remove(_undo.First!.Value.Id);
            _undo.RemoveFirst();
        }

        return true;
    }

    public bool Undo()
    {
        if (IsOpen || _undo.Last?.Value is not { } step)
            return false;

        _undo.RemoveLast();
        _redo.Push(step);
        _change = ++_lastStep;
        var undone = false;
        foreach (var (key, change) in step.Changes)
        {
            if (StampOf(key) != step.Id)
                continue;

            Restore(key, change.Before, change.StampBefore);
            undone = true;
        }

        return undone;
    }

    public bool Redo()
    {
        if (IsOpen || !_redo.TryPop(out var step))
            return false;

        _undo.AddLast(step);
        _change = ++_lastStep;
        var redone = false;
        foreach (var (key, change) in step.Changes)
        {
            if (StampOf(key) != change.StampBefore)
                continue;

            Restore(key, change.After, step.Id);
            redone = true;
        }

        return redone;
    }

    public IReadOnlyDictionary<EditKey, PendingEdit> StartSending(int maxObjects, int maxTiles)
    {
        if (_sending.Count > 0)
            throw new InvalidOperationException("The previous edits are not accepted yet.");

        var objects = 0;
        var tiles = 0;
        foreach (var (key, edit) in _waiting)
        {
            var fits = key.Kind switch
            {
                EditKind.Object => ++objects <= maxObjects,
                EditKind.Tile => ++tiles <= maxTiles,
                _ => true
            };
            if (fits)
                _sending[key] = edit;
        }

        foreach (var key in _sending.Keys)
            _waiting.Remove(key);

        return _sending;
    }

    public IEnumerable<KeyValuePair<EditKey, PendingEdit>> AllPending() => _sending.Where(e => !_waiting.ContainsKey(e.Key)).Concat(_waiting);

    public void Accept(int sequence)
    {
        if (_sending.Count == 0)
            return;

        _unsaved.Enqueue((sequence, _sending.Keys.ToList()));
        _sending = [];
    }

    public void Saved(int sequence)
    {
        while (_unsaved.TryPeek(out var batch) && batch.Sequence <= sequence)
            _unsaved.Dequeue();
    }

    public void ApplyRemote(EditKey key, object? value, int sequence)
    {
        var stamp = -sequence;
        if (_sending.TryGetValue(key, out var sending))
        {
            if (!sending.IsUndo)
            {
                ApplyBelow(key, sending, value, stamp, true);
                return;
            }

            _sending.Remove(key);
            if (_waiting.TryGetValue(key, out var next))
                next.ServerValue = value;
        }

        if (_waiting.TryGetValue(key, out var waiting) && !waiting.IsUndo)
        {
            ApplyBelow(key, waiting, value, stamp, false);
            return;
        }

        _waiting.Remove(key);
        if (_stamps.ContainsKey(key))
            _stamps[key] = stamp;
        target.Set(key, value);
    }

    public void DropSending(int sequence)
    {
        var dropped = _sending;
        _sending = [];
        foreach (var (key, edit) in dropped)
        {
            if (_waiting.TryGetValue(key, out var waiting))
            {
                waiting.ServerValue = edit.ServerValue;
                continue;
            }

            Show(key, edit.ServerValue, -sequence);
        }
    }

    public void ReturnSending()
    {
        foreach (var (key, edit) in _sending)
        {
            if (!_waiting.TryGetValue(key, out var waiting))
            {
                _waiting[key] = edit;
                continue;
            }

            waiting.StampBelow = edit.StampBelow;
            waiting.ServerValue = edit.ServerValue;
            waiting.IsUndo = waiting.IsUndo && !IsOwnAbove(key, StampOf(key), edit.StampBelow);
        }

        _sending = [];
    }

    public void ReturnUnsaved(int savedSequence, Func<EditKey, object?> serverValue)
    {
        Saved(savedSequence);
        _change = ++_lastStep;
        foreach (var key in _unsaved.SelectMany(b => b.Keys).ToHashSet())
        {
            if (_waiting.TryGetValue(key, out var waiting))
                waiting.ServerValue = serverValue(key);
            else if (StampOf(key) >= 0)
                _waiting[key] = new PendingEdit { Value = target.Get(key), ServerValue = serverValue(key), StampBelow = StampOf(key), Change = _change };
        }

        _unsaved.Clear();
    }

    public bool IsPending(EditKey key) => _waiting.ContainsKey(key) || _sending.ContainsKey(key);

    public IEnumerable<(EditKey Key, object? ServerValue)> WaitingServerValues() => _waiting.Select(e => (e.Key, e.Value.ServerValue)).ToList();

    private void ApplyBelow(EditKey key, PendingEdit lowest, object? value, int stamp, bool isSending)
    {
        if (ChangeAbove(key, StampOf(key), lowest.StampBelow) is { } change)
        {
            change.Before = value;
            change.StampBefore = stamp;
        }
        else if (isSending && _waiting.TryGetValue(key, out var waiting) && waiting.IsUndo)
        {
            waiting.Value = value;
            Show(key, value, stamp);
        }
        else if (_steps.TryGetValue(StampOf(key), out var top) && top.Changes.TryGetValue(key, out var last))
        {
            last.Before = value;
            last.StampBefore = stamp;
        }

        lowest.StampBelow = stamp;
        lowest.ServerValue = value;
    }

    private void Restore(EditKey key, object? value, int stamp)
    {
        var before = target.Get(key);
        var stampNow = StampOf(key);
        Show(key, value, stamp);

        if (!_waiting.TryGetValue(key, out var waiting))
        {
            _waiting[key] = new PendingEdit { Value = value, ServerValue = ServerValueOf(key, before), StampBelow = stampNow, IsUndo = true, Change = _change };
            return;
        }

        if (stamp == waiting.StampBelow && Equals(value, waiting.ServerValue))
        {
            _waiting.Remove(key);
            return;
        }

        waiting.Value = value;
        waiting.IsUndo = !IsOwnAbove(key, stamp, waiting.StampBelow);
        waiting.Change = _change;
    }

    private void Show(EditKey key, object? value, int stamp)
    {
        _stamps[key] = stamp;
        target.Set(key, value);
    }

    private object? ServerValueOf(EditKey key, object? shown) => _sending.TryGetValue(key, out var sending) ? sending.Value : shown;

    private bool IsOwnAbove(EditKey key, int stamp, int stampBelow) => ChangeAbove(key, stamp, stampBelow) is not null;

    private EditChange? ChangeAbove(EditKey key, int stamp, int stampBelow)
    {
        while (stamp > 0 && _steps.TryGetValue(stamp, out var step) && step.Changes.TryGetValue(key, out var change))
        {
            if (change.StampBefore == stampBelow)
                return change;

            stamp = change.StampBefore;
        }

        return null;
    }

    private int StampOf(EditKey key) => _stamps.GetValueOrDefault(key);
}
