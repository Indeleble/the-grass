using System;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Runs the job in a worker thread and leaves its result in a slot that the view takes in its frame. The job reads
/// an immutable capture, so nothing here touches the main thread.
/// </summary>
public sealed class ThreadPreviewExecutor : IPreviewExecutor
{
    private PreviewResult? _done;

    public void Start(Func<PreviewResult> job)
    {
        ArgumentNullException.ThrowIfNull(job);
        _ = Task.Run(() => Volatile.Write(ref _done, job()));
    }

    public bool TryTake([NotNullWhen(true)] out PreviewResult? result)
    {
        result = Interlocked.Exchange(ref _done, null);
        return result is not null;
    }
}
