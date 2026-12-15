using System;
using System.Diagnostics.CodeAnalysis;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Where the jobs of the preview run. It does one at a time (the query keeps the order) and hands the result back
/// only when the view asks for it, never by calling into the main thread (ADR-0016 D7).
/// </summary>
public interface IPreviewExecutor
{
    /// <summary>Starts the job, which must not throw. Called only when the previous result was taken.</summary>
    void Start(Func<PreviewResult> job);

    /// <summary>Takes the result of the job if it ended; each result is given once.</summary>
    bool TryTake([NotNullWhen(true)] out PreviewResult? result);
}

/// <summary>Runs the job at once, in the calling thread: the reference of the others, and the one of the tests.</summary>
public sealed class InlinePreviewExecutor : IPreviewExecutor
{
    private PreviewResult? _done;

    public void Start(Func<PreviewResult> job)
    {
        ArgumentNullException.ThrowIfNull(job);
        _done = job();
    }

    public bool TryTake([NotNullWhen(true)] out PreviewResult? result)
    {
        result = _done;
        _done = null;
        return result is not null;
    }
}
