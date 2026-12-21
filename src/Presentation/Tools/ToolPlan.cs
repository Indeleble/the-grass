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

    /// <param name="minNodeSpacingMm">The node spacing of the roads data; two points may be exactly this apart.</param>
    public ToolPlan(int minNodeSpacingMm)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(minNodeSpacingMm);
        _minSpacingSquared = (long)minNodeSpacingMm * minNodeSpacingMm;
        _history = new PlanHistory(_content);
        Strokes = _content.Strokes.AsReadOnly();
        CurrentStroke = _content.Current.AsReadOnly();
    }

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
    public string? PlacePoint(double xMetres, double zMetres, Anchor anchor = default)
    {
        _ = anchor;
        var point = new Mm2(ToMillimetres(xMetres), ToMillimetres(zMetres));
        if (_content.Current.Count > 0 && IsTooClose(_content.Current[^1], point))
        {
            return JunctionLimits.NodeSpacingReason;
        }

        Do(new PointPlaced(point));
        return null;
    }

    /// <summary>
    /// Adds an arc from the last point to the resolved end, which is rounded to millimetres here and never again.
    /// </summary>
    /// <param name="span">The arc, with its sagitta in millimetres and whether it was opened to the minimum radius.</param>
    /// <returns>Null, or the id of the reason why the arc was not placed.</returns>
    /// <exception cref="InvalidOperationException">There is no stroke in progress for the arc to start from.</exception>
    public string? PlaceArc(double endXMetres, double endZMetres, PlanSpan span, Anchor anchor = default) =>
        throw new NotImplementedException();

    /// <summary>The stroke in progress, with its anchors and spans; null when there is none.</summary>
    public PlanStroke? CurrentPlanStroke => throw new NotImplementedException();

    /// <summary>
    /// Opens a finished stroke again as the stroke in progress, to be continued from one of its ends (rule 11): from
    /// its start it is reversed. One step.
    /// </summary>
    /// <exception cref="ArgumentException">The stroke is not of the plan.</exception>
    /// <exception cref="InvalidOperationException">A stroke is already in progress.</exception>
    public void Reopen(PlanStroke stroke, StrokeEnd end) => throw new NotImplementedException();

    public void FinishStroke()
    {
        if (_content.Current.Count > 0)
        {
            Do(new StrokeFinished(new PlanStroke(_content.Current)));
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

    public void Undo() => RaiseIf(_history.Undo());

    public void Redo() => RaiseIf(_history.Redo());

    public bool TryStepBack(bool undoesPoints)
    {
        var undone = undoesPoints && _history.UndoLastPoint();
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
        _content.Current.Clear();
        _history.Clear();
        return true;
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

    private static int ToMillimetres(double metres) =>
        checked((int)Math.Round(metres * MillimetresPerMetre, MidpointRounding.AwayFromZero));
}
