using MythByte.Shared.Responses;

namespace MythByte.MapEditor.Server;

public class ServerWork
{
    private Task? _task;
    private Func<bool>? _isDone;
    private Action? _finish;

    public string Label { get; private set; } = string.Empty;
    public bool IsBusy => _task is not null || _isDone is not null;

    public void Run<T>(string label, Func<Task<ApiResponse<T>>> call, Action<ApiResponse<T>> done)
    {
        if (IsBusy)
            throw new InvalidOperationException("Wait until the server has answered.");

        var task = call();
        if (task.IsCompletedSuccessfully)
        {
            done(task.Result);
            return;
        }

        Label = label;
        _task = task;
        _finish = () => done(task.GetAwaiter().GetResult());
    }

    public void Wait(string label, Func<bool> isDone, Action done)
    {
        if (IsBusy)
            throw new InvalidOperationException("Wait until the server has answered.");

        Label = label;
        _isDone = isDone;
        _finish = done;
    }

    public void Update()
    {
        if (!IsBusy || _task is { IsCompleted: false } || _isDone?.Invoke() == false)
            return;

        var finish = _finish;
        _task = null;
        _isDone = null;
        _finish = null;
        finish?.Invoke();
    }
}
