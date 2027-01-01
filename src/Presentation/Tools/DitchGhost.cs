using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;

namespace TheGrass.Presentation.Tools;

/// <summary>What the ghost of the ditch tool has to show: the stroke in progress as the click at the cursor would
/// leave it.</summary>
/// <param name="Strokes">That stroke; two if the click would cut it, as after a change of size.</param>
/// <param name="Traces">Every trace of the plan with the click, as the evaluator is asked about them.</param>
/// <param name="First">The index in <paramref name="Traces"/> of the first one of <paramref name="Strokes"/>.</param>
/// <param name="Answer">The ditches of the whole plan with the click; null while they are not here.</param>
public sealed record DitchGhostView(
    ImmutableArray<PlanStroke> Strokes, ImmutableArray<DitchTrace> Traces, int First, DitchPlanPreview? Answer);

/// <summary>
/// The ghost of a ditch (story obras-hidraulicas 016c): where a ditch stops is only known to the evaluator, so it is
/// asked about the plan with the parts the cursor would add, with a query of its own: one runs, and after it the last
/// place of the cursor is asked. The plan of the tool is not touched. It belongs to the view thread.
/// </summary>
public sealed class DitchGhost
{
    private readonly DitchPlanController _controller;
    private readonly PreviewQuery<DitchPlan> _query;

    // What the view was made from.
    private readonly List<FittedPart> _added = [];
    private int _version = -1;

    private ImmutableArray<int> _chunks = [];

    // Bumped by every new view, so that the answer of an earlier one is not taken for it.
    private long _inputs;
    private long _asked;
    private CaptureSignature _askedSignature;
    private PreviewResult? _taken;

    // A publication not yet looked at: it waits while a query runs.
    private bool _published;

    internal DitchGhost(DitchPlanController controller, PreviewQuery<DitchPlan> query) =>
        (_controller, _query) = (controller, query);

    /// <summary>Null with no ghost; the same object while it does not change.</summary>
    public DitchGhostView? View { get; private set; }

    /// <summary>The chunks the query reads, to be added to the interest of the view; empty with no ghost.</summary>
    internal ImmutableArray<int> Region { get; private set; } = [];

    internal void PublicationApplied() => _published = true;

    /// <summary>Called every frame.</summary>
    /// <param name="added">The lines or arcs the click would add to the stroke in progress; empty with none.</param>
    public void Frame(IReadOnlyList<FittedPart> added)
    {
        ArgumentNullException.ThrowIfNull(added);
        if (_version != _controller.Plan.Version || !IsAdded(added))
        {
            Follow(added);
        }

        if (View is null)
        {
            _query.Collect();
            return;
        }

        Ask();
        Take();
    }

    private bool IsAdded(IReadOnlyList<FittedPart> added)
    {
        if (added.Count != _added.Count)
        {
            return false;
        }

        for (var part = 0; part < added.Count; part++)
        {
            if (added[part] != _added[part])
            {
                return false;
            }
        }

        return true;
    }

    private void Follow(IReadOnlyList<FittedPart> added)
    {
        _version = _controller.Plan.Version;
        _added.Clear();
        _added.AddRange(added);
        _inputs++;
        if (_controller.Plan.StrokesAfter(added) is not { } strokes)
        {
            (View, Region, _chunks) = (null, [], []);
            return;
        }

        var first = _controller.Plan.Strokes.Count;
        _chunks = _controller.ChunksOf(strokes);
        Region = _controller.Declare(_chunks);
        View = new([.. strokes.Skip(first)], _controller.PlanOf(strokes).Traces, first, null);
    }

    // A publication that changes what the query reads asks again, and meanwhile the answer in view stays.
    private void Ask()
    {
        _query.Collect();
        if (_query.IsCalculating || View!.Traces.IsEmpty || !_controller.HasArrived(Region))
        {
            return;
        }

        var changed = _published && _controller.SignatureOf(_chunks) != _askedSignature;
        _published = false;
        if (_asked == _inputs && !changed)
        {
            return;
        }

        _asked = _inputs;
        _askedSignature = _controller.SignatureOf(_chunks);
        _query.Request(
            DitchPlanController.ToolId, _inputs, _controller.AfterTheQueue(View.Traces), _controller.CaptureOf(_chunks));
        _query.Collect();
    }

    private void Take()
    {
        if (_query.Current is { Succeeded: true } answer && answer.Version == _inputs && !ReferenceEquals(answer, _taken))
        {
            _taken = answer;
            View = View! with { Answer = _controller.DetailOf(answer) };
        }
    }
}
