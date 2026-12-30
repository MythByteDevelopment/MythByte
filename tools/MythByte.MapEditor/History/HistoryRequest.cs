using MythByte.Shared.Responses;

namespace MythByte.MapEditor.History;

public sealed class HistoryRequest<T>
{
    private Task<ApiResponse<T>>? _task;
    private Action<ApiResponse<T>>? _done;

    public bool IsBusy => _task is not null;

    public void Start(Task<ApiResponse<T>> task, Action<ApiResponse<T>> done)
    {
        _task = task;
        _done = done;
    }

    public void Cancel()
    {
        _task = null;
        _done = null;
    }

    public void Update()
    {
        if (_task is not { IsCompleted: true } task || _done is not { } done)
            return;

        Cancel();
        done(task.GetAwaiter().GetResult());
    }
}
