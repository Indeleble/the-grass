using System;
using System.Threading.Tasks;
using Godot;

namespace TheGrass.WaterGpu;

/// <summary>
/// Runs work on the render thread of Godot and waits for it (ADR-0001, salvedad M1; hydrology 029e): the only way
/// the GPU water touches the RenderingDevice from another thread. With the default thread model the render thread
/// is the main one, so work from elsewhere waits for the next frame; whoever waits for the simulation thread on the
/// main thread has to <see cref="Close"/> this first, or neither would go on.
/// </summary>
public sealed class GpuRenderThread
{
    private readonly TaskCompletionSource _closed = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>For the harness only: called on the thread that runs each work, before it.</summary>
    internal Action? Observer { get; set; }

    /// <summary>The works queued for the render thread that it has not taken yet.</summary>
    public int Owed => throw new NotImplementedException();

    /// <exception cref="OperationCanceledException">Closed before the work ran.</exception>
    public T Run<T>(Func<T> work)
    {
        ArgumentNullException.ThrowIfNull(work);
        if (RenderingServer.IsOnRenderThread())
        {
            Observer?.Invoke();
            return work();
        }

        var call = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var observer = Observer;
        RenderingServer.CallOnRenderThread(Callable.From(() => Execute(call, work, observer)));
        Task.WaitAny(call.Task, _closed.Task);

        // A failure of the work is thrown as it was, as if it had run on this thread.
        return call.Task.IsCompleted
            ? call.Task.GetAwaiter().GetResult()
            : throw new OperationCanceledException("The render thread of the GPU water was closed.");
    }

    /// <exception cref="OperationCanceledException">Closed before the work ran.</exception>
    public void Run(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);
        Run(() =>
        {
            work();
            return true;
        });
    }

    /// <summary>The work not yet run is dropped and every wait ends, now and from now on.</summary>
    public void Close() => _closed.TrySetResult();

    // On the render thread.
#pragma warning disable CA1031 // Do not catch general exception types: it goes back to the thread that asked.
    private void Execute<T>(TaskCompletionSource<T> call, Func<T> work, Action? observer)
    {
        if (_closed.Task.IsCompleted)
        {
            call.TrySetCanceled();
            return;
        }

        try
        {
            observer?.Invoke();
            call.TrySetResult(work());
        }
        catch (Exception failure)
        {
            call.TrySetException(failure);
        }
    }
#pragma warning restore CA1031
}
