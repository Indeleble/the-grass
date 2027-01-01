using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;

namespace TheGrass.Presentation.Tools;

/// <summary>The plan a tool asks about and the capture it is evaluated against.</summary>
internal sealed record PlanRequest<TPlan>(TPlan Plan, PreviewCapture Capture);

/// <summary>What is proper to each tool in asking about its plan.</summary>
/// <param name="Chunks">The chunks of the plan whose content, if it changes, makes the answer no longer hold.</param>
/// <param name="Request">What to ask over those chunks; null if the plan has nothing to ask about.</param>
internal sealed record PlanQuestion<TPlan>(
    string ToolId, Func<ImmutableArray<int>> Chunks, Func<ImmutableArray<int>, PlanRequest<TPlan>?> Request);

/// <summary>The strokes of a plan that enter a query, the one in progress included, and the chunks of all it shows:
/// what finishing would drop is not evaluated, but its chunks are declared, to have them when the next point comes.
/// Both are worked out once per version of the plan.</summary>
internal sealed class PlanStrokes(ToolPlan plan, Func<IReadOnlyList<PlanStroke>, ImmutableArray<int>> chunksOf)
{
    private int _version = -1;
    private ImmutableArray<PlanStroke> _kept = [];
    private ImmutableArray<int> _chunks = [];

    public ImmutableArray<PlanStroke> Kept
    {
        get
        {
            Refresh();
            return _kept;
        }
    }

    public ImmutableArray<int> Chunks
    {
        get
        {
            Refresh();
            return _chunks;
        }
    }

    private void Refresh()
    {
        if (_version == plan.Version)
        {
            return;
        }

        var seen = PlanConfirmation.StrokesSeen(plan);
        _kept = [.. seen.Where(plan.WouldKeep)];
        _chunks = chunksOf(seen);
        _version = plan.Version;
    }
}

/// <summary>When a tool asks about its plan, and when the answer no longer holds (ADR-0016 D8): it asks when the plan
/// changed, or when a publication changed what the plan reads, and never before the awaited region has arrived. It
/// belongs to the view thread.</summary>
internal sealed class PlanQuery<TPlan>(
    ToolPlan plan, CaptureBuilder capture, PreviewQuery<TPlan> seen, PlanQuestion<TPlan> question)
{
    private readonly PlanRegion _region = new();

    private long _askedVersion = -1;
    private CaptureSignature _askedSignature;

    // A publication was taken since the last frame.
    private bool _stale;

    /// <summary>The answer to the plan as it is now; null while it is not here.</summary>
    public PreviewResult? Current =>
        seen.Current is { } answer && answer.Version == plan.Version ? answer : null;

    /// <summary>Keeps the region declared for the plan, which <see cref="Frame"/> awaits.</summary>
    /// <returns>That same region.</returns>
    public ImmutableArray<int> Declared(ImmutableArray<int> region) => _region.Ask(region);

    /// <summary>The view took a publication built for those chunks.</summary>
    public void PublicationApplied(ImmutableArray<int> builtFor)
    {
        _region.Serve(builtFor);
        _stale = true;
    }

    /// <summary>Whether the latest publication was built with all those chunks.</summary>
    public bool Covers(ImmutableArray<int> region) => _region.Covers(region);

    /// <summary>Asks if it is due once the declared region has arrived, and takes the answer.</summary>
    public void Frame() => AskIfDue(_region.HasArrived);

    /// <summary>As <see cref="Frame"/>, for a tool whose region is declared elsewhere.</summary>
    public void FrameAwaiting(ImmutableArray<int> region) => AskIfDue(Covers(region));

    /// <summary>Takes an answer on its way, asking nothing.</summary>
    public void Collect() => seen.Collect();

    private void AskIfDue(bool arrived)
    {
        if (arrived && (_askedVersion != plan.Version || (_stale && WhatItReadsChanged())))
        {
            Ask();
        }

        _stale = false;
        seen.Collect();
    }

    private bool WhatItReadsChanged() => capture.Signature(question.Chunks().AsSpan()) != _askedSignature;

    private void Ask()
    {
        _askedVersion = plan.Version;
        var chunks = question.Chunks();
        _askedSignature = capture.Signature(chunks.AsSpan());
        if (question.Request(chunks) is { } request)
        {
            seen.Request(question.ToolId, plan.Version, request.Plan, request.Capture);
        }
    }
}
