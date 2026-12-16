using System;
using TheGrass.Simulation.Preview;

namespace TheGrass.Presentation.Tools;

/// <summary>What a query reads: the readers of an immutable capture of what was published, and its step.</summary>
public readonly record struct PreviewCapture(IWorldReaders Readers, long Step);

/// <summary>
/// The query of the preview of one plan type (ADR-0016 D7): one query runs and one waits, a new request replaces the
/// one that waits, and the answer is taken in the frame with <see cref="Collect"/>. It belongs to the view thread.
/// Versions, not clocks, tell which answer is current.
/// </summary>
public sealed class PreviewQuery<TPlan>(IPlanEvaluator<TPlan> evaluator, IPreviewExecutor executor)
{
    private (string PlanId, long Version)? _asked;
    private Func<PreviewResult>? _waiting;
    private bool _running;

    /// <summary>The answer to the plan and version asked last; null while it is not here.</summary>
    public PreviewResult? Current =>
        LastReceived is { } last && _asked is { } asked && last.PlanId == asked.PlanId && last.Version == asked.Version
            ? last
            : null;

    /// <summary>The newest answer that arrived, current or not: shown as «calculating» when it is not.</summary>
    public PreviewResult? LastReceived { get; private set; }

    public bool IsCalculating => _running || _waiting is not null;

    /// <summary>True only for a correct answer to what is asked now.</summary>
    public bool CanConfirm => Current is { Succeeded: true };

    public void Request(string planId, long version, TPlan plan, PreviewCapture capture)
    {
        ArgumentException.ThrowIfNullOrEmpty(planId);
        _asked = (planId, version);
        var job = () => Evaluate(planId, version, plan, capture);
        if (_running)
        {
            _waiting = job;
            return;
        }

        Start(job);
    }

    /// <summary>Takes the answer that ended, if any, and starts the request that waited.</summary>
    public void Collect()
    {
        if (!executor.TryTake(out var result))
        {
            return;
        }

        LastReceived = result;
        _running = false;
        if (_waiting is { } next)
        {
            _waiting = null;
            Start(next);
        }
    }

    private void Start(Func<PreviewResult> job)
    {
        _running = true;
        executor.Start(job);
    }

    private PreviewResult Evaluate(string planId, long version, TPlan plan, PreviewCapture capture)
    {
        try
        {
            var evaluation = new PlanEvaluation();
            evaluator.Evaluate(in plan, capture.Readers, evaluation);
            return PreviewResult.Success(planId, version, capture.Step, evaluation);
        }
#pragma warning disable CA1031 // Any failure of an evaluator is a state of the preview, never a crash of the view.
        catch (Exception exception)
#pragma warning restore CA1031
        {
            return PreviewResult.Failure(planId, version, capture.Step, DescriptionOf(exception));
        }
    }

    // A failure needs a text, and an exception may carry none.
    private static string DescriptionOf(Exception exception) =>
        string.IsNullOrEmpty(exception.Message) ? exception.GetType().Name : exception.Message;
}
