#pragma warning disable CA1822 // Signatures without behaviour, for the failing tests.
using System;
using System.Collections.Generic;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tools;

public enum PlanState
{
    Empty,
    Drawing,
    Planned,
}

/// <summary>The unconfirmed plan of a tool: several strokes and the one being drawn (rule 1).</summary>
public sealed class ToolPlan : IToolPlanSlot
{
    private const int MillimetresPerMetre = 1000;

    private readonly PlanContent _content = new();
    private readonly PlanHistory _history;
    private readonly long _minSpacingSquared;
    private Func<StrokeSize>? _sizeSource;

    /// <param name="minPointSpacingMm">The least distance between two points of a stroke, which may be exactly this
    /// apart: the node spacing of the roads, or the point spacing of the terrain tool.</param>
    public ToolPlan(int minPointSpacingMm)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minPointSpacingMm);
        _minSpacingSquared = (long)minPointSpacingMm * minPointSpacingMm;
        _history = new PlanHistory(_content);
        Strokes = _content.Strokes.AsReadOnly();
        CurrentStroke = _content.Current.AsReadOnly();
    }

    /// <summary>The id of the reason why a click is ignored: the plan holds strokes of another sub-tool.</summary>
    public const string OtherSubToolReason = "plan_of_another_sub_tool";

    /// <summary>Gives the plan what a sub-tool draws like. A plan without one never sizes nor cuts a stroke.</summary>
    public void Register(StrokeRule rule) => _sizeSource = rule.Size ?? _sizeSource;

    /// <summary>Gives the plan who says which sub-tool is active; without it, the first one registered is.</summary>
    public void FollowSubTool(Func<SubTool> active)
    {
    }

    /// <summary>The sub-tool of what the plan holds; null while it is empty.</summary>
    public SubTool? SubTool => null;

    /// <summary>Whether finishing the stroke would keep it in the plan.</summary>
    public bool WouldKeep(PlanStroke stroke) => true;

    public IReadOnlyList<PlanStroke> Strokes { get; }

    public IReadOnlyList<Mm2> CurrentStroke { get; }

    public PlanState State => _content.Current.Count > 0 ? PlanState.Drawing
        : _content.Strokes.Count > 0 ? PlanState.Planned
        : PlanState.Empty;

    public bool HasContent => State != PlanState.Empty;

    public bool CanUndo => _history.CanUndo;

    public bool CanRedo => _history.CanRedo;

    /// <summary>Raised by every change, so that a preview knows when it is stale.</summary>
    public int Version { get; private set; }

    /// <summary>Adds the resolved point of the cursor, which is rounded to millimetres here and never again.</summary>
    /// <returns>Null, or the id of the reason why the point was not placed.</returns>
    public string? PlacePoint(double xMetres, double zMetres, Anchor anchor = default) =>
        Place(ToMillimetres(xMetres, zMetres), anchor, default);

    /// <summary>
    /// Adds an arc from the last point to the resolved end, which is rounded to millimetres here and never again: one
    /// click, and one step.
    /// </summary>
    /// <param name="span">The arc, with its sagitta in millimetres and whether it was opened to the minimum radius.</param>
    /// <returns>Null, or the id of the reason why the arc was not placed.</returns>
    /// <exception cref="InvalidOperationException">There is no stroke in progress for the arc to start from.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// An arc over half a turn, which has to be split before it is placed (ADR-0016 D3).
    /// </exception>
    public string? PlaceArc(double endXMetres, double endZMetres, PlanSpan span, Anchor anchor = default)
    {
        if (_content.Current.Count == 0)
        {
            throw new InvalidOperationException("An arc starts at the last point of the stroke in progress.");
        }

        var end = ToMillimetres(endXMetres, endZMetres);
        if (IsTooClose(_content.Current[^1], end))
        {
            return JunctionLimits.NodeSpacingReason;
        }

        // Called for its check alone: the limit of half the chord is written only there.
        _ = ArcSampling.ChordCount(_content.Current[^1], end, span.Primitive.SagittaMm);

        return Place(end, anchor, span);
    }

    /// <summary>The stroke in progress, with its anchors and spans; null when there is none.</summary>
    public PlanStroke? CurrentPlanStroke => _content.Current.Count > 0 ? _content.CurrentStroke() : null;

    /// <summary>
    /// Opens a finished stroke again as the stroke in progress, to be continued from one of its ends (rule 11): from
    /// its start it is reversed. One step, which undoing turns back into the stroke as it was, in its place.
    /// </summary>
    /// <exception cref="ArgumentException">The stroke is not of the plan.</exception>
    /// <exception cref="InvalidOperationException">A stroke is already in progress.</exception>
    public void Reopen(PlanStroke stroke, StrokeEnd end)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        var index = _content.Strokes.IndexOf(stroke);
        if (index < 0)
        {
            throw new ArgumentException("Only a finished stroke of this plan can be reopened.", nameof(stroke));
        }

        if (_content.Current.Count > 0)
        {
            throw new InvalidOperationException("A stroke is in progress: it has to be finished first.");
        }

        Do(new StrokeReopened(stroke, end == StrokeEnd.Start ? stroke.Reversed() : stroke, index));
    }

    public void FinishStroke()
    {
        if (_content.Current.Count > 0)
        {
            Do(new StrokeFinished(_content.CurrentStroke()));
        }
    }

    /// <summary>Takes in a withdrawn or rejected plan, as new strokes and a single step (rule 8).</summary>
    public void Return(IReadOnlyList<PlanStroke> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (strokes.Count > 0)
        {
            Do(new PlanReturned([.. strokes]));
        }
    }

    /// <summary>
    /// Applies a change of option of the tool. With points in the plan it is also a step (rule 6), in order with them;
    /// with an empty plan the option is only remembered for the next stroke (rule 9). Discarding does not revert it.
    /// </summary>
    public void Adjust(Action apply, Action revert)
    {
        ArgumentNullException.ThrowIfNull(apply);
        ArgumentNullException.ThrowIfNull(revert);
        if (HasContent)
        {
            Do(new OptionAdjusted(apply, revert));
            return;
        }

        apply();
        Version++;
    }

    public void Undo() => RaiseIf(_history.Undo());

    public void Redo() => RaiseIf(_history.Redo());

    public bool TryStepBack()
    {
        var undone = _history.UndoLastPoint();
        RaiseIf(undone);
        return undone;
    }

    // Selection and armed gestures arrive with the sub-tools that have them.
    public void ReleaseSelectionAndGesture()
    {
    }

    /// <summary>Empties the plan and its history; discarding is not a step.</summary>
    /// <returns>False if the plan has content and the player has not confirmed yet (rule 7).</returns>
    public bool TryDiscard(bool confirmed)
    {
        if (HasContent && !confirmed)
        {
            return false;
        }

        RaiseIf(HasContent);
        _content.Strokes.Clear();
        _content.ClearCurrent();
        _history.Clear();
        return true;
    }

    private string? Place(Mm2 point, Anchor anchor, PlanSpan span)
    {
        if (_content.Current.Count > 0 && IsTooClose(_content.Current[^1], point))
        {
            return JunctionLimits.NodeSpacingReason;
        }

        Do(StepTo(point, anchor, span));
        return null;
    }

    // The second point of a stroke fixes its size; a later one under another size cuts it (rule 6). The cut waits for
    // the click, so that changing an option alone never leaves a stroke of one point.
    private IPlanStep StepTo(Mm2 point, Anchor anchor, PlanSpan span)
    {
        var size = _content.Current.Count > 0 ? _sizeSource?.Invoke() : null;
        if (size is null || size == _content.CurrentSize)
        {
            return new PointPlaced(point, anchor, span);
        }

        var sized = new PointPlaced(point, anchor, span, size);
        return _content.Current.Count == 1 ? sized : new StrokeCut(_content.CurrentStroke(), sized);
    }

    private void Do(IPlanStep step)
    {
        _history.Do(step);
        Version++;
    }

    private void RaiseIf(bool changed) => Version += changed ? 1 : 0;

    private bool IsTooClose(Mm2 last, Mm2 point)
    {
        long x = point.X - last.X;
        long z = point.Z - last.Z;
        return (x * x) + (z * z) < _minSpacingSquared;
    }

    private static Mm2 ToMillimetres(double xMetres, double zMetres) =>
        new(ToMillimetres(xMetres), ToMillimetres(zMetres));

    private static int ToMillimetres(double metres) =>
        checked((int)Math.Round(metres * MillimetresPerMetre, MidpointRounding.AwayFromZero));
}
