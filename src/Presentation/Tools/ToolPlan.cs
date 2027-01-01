using System;
using System.Collections.Generic;
using System.Linq;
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
    private readonly StrokeRules _rules = new();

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

    /// <summary>Gives the plan what a sub-tool draws like. A plan without rules never sizes nor cuts a stroke.</summary>
    public void Register(StrokeRule rule)
    {
        ArgumentNullException.ThrowIfNull(rule);
        _rules.Register(rule);
        if (rule.FirstBed is { } bed)
        {
            _history.ChooseBed(bed);
        }
    }

    /// <summary>Makes the strokes started while it says so footbridges; without it every stroke is a road.</summary>
    public void LayFootbridges(FootbridgeDrawing drawing)
    {
        ArgumentNullException.ThrowIfNull(drawing);
        Footbridges = drawing;
    }

    internal FootbridgeDrawing? Footbridges { get; private set; }

    /// <summary>Gives the plan who says which sub-tool is active; without it, the first one registered is.</summary>
    public void FollowSubTool(Func<SubTool> active) => _rules.Follow = active;

    /// <summary>The corner of the map away from its origin; null while nobody says it.</summary>
    internal Mm2? FarCorner { get; set; }

    /// <summary>The sub-tool of what the plan holds; null while it is empty.</summary>
    public SubTool? SubTool => _history.Drawn;

    /// <summary>Makes an option of a sub-tool go with its plan: undoing the plan to nothing and doing it again gives the
    /// option the value it had, not the one chosen meanwhile.</summary>
    /// <param name="hold">Holds the value as it is, and returns what puts it back.</param>
    internal void Keep(SubTool subTool, Func<Action> hold) => _history.Keep(subTool, hold);

    /// <summary>Whether finishing the stroke would keep it in the plan.</summary>
    public bool WouldKeep(PlanStroke stroke)
    {
        ArgumentNullException.ThrowIfNull(stroke);
        return _rules.Keeps(stroke);
    }

    public IReadOnlyList<PlanStroke> Strokes { get; }

    public IReadOnlyList<Mm2> CurrentStroke { get; }

    /// <summary>The control point of a curve of three points that waits for its end; null with no gesture armed.
    /// </summary>
    public Mm2? ArmedControl { get; private set; }

    internal void Arm(Mm2 control) => ArmedControl = control;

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

    // A point already in the millimetres of the plan.
    internal string? PlacePoint(Mm2 point, Anchor anchor) => Place(point, anchor, default);

    // The one or two parts of a curve mode from the last point, which the click added as a single step. The join of
    // two arcs is not a click: the node spacing is asked of the end alone. An arc over half a turn has to be split
    // before it gets here (ADR-0016 D3).
    internal string? PlaceCurve(FittedPart first, FittedPart? second, Anchor endAnchor)
    {
        if (_content.Current.Count == 0)
        {
            throw new InvalidOperationException("A curve starts at the last point of the stroke in progress.");
        }

        if (RefusalOf(second?.End ?? first.End) is { } reason)
        {
            return reason;
        }

        CheckHalfTurn(_content.Current[^1], first);
        if (second is { } next)
        {
            CheckHalfTurn(first.End, next);
        }

        Do(StepAlong(first, second, endAnchor));
        return null;
    }

    /// <summary>The strokes the plan would have, the one in progress last, after a click that added those parts to
    /// it. The plan stays as it is.</summary>
    /// <param name="parts">One or two lines or arcs from the last point of the stroke in progress.</param>
    /// <returns>Null where that click would place nothing, or there is no stroke in progress.</returns>
    internal IReadOnlyList<PlanStroke>? StrokesAfter(IReadOnlyList<FittedPart> parts)
    {
        if (parts.Count == 0 || _content.Current.Count == 0 || RefusalOf(parts[^1].End) is not null)
        {
            return null;
        }

        var step = StepAlong(parts[0], parts.Count > 1 ? parts[1] : null, default);
        var after = new PlanContent();
        after.Load(Current());
        step.Apply(after);
        var last = after.CurrentStroke();
        // As the history does: the ditch a cut starts takes its depth as intake.
        var bed = step.CutsStroke ? Bed?.AtItsDepth : Bed;

        return [.. _content.Strokes, .. after.Strokes, bed is { } own ? last.WithBed(own) : last];
    }

    private IPlanStep StepAlong(FittedPart first, FittedPart? second, Anchor endAnchor)
    {
        var step = StepTo(
            first.End,
            second is null ? endAnchor : default,
            PlanSpan.Of(first, second is null ? CurveJoin.None : CurveJoin.AtEnd));

        return second is { } last
            ? new TwoArcsPlaced(
                step,
                new PointPlaced(last.End, endAnchor, PlanSpan.Of(last, CurveJoin.AtStart))
                {
                    SubTool = _content.CurrentSubTool,
                })
            : step;
    }

    /// <summary>The stroke in progress, with its anchors and spans; null when there is none.</summary>
    public PlanStroke? CurrentPlanStroke => _content.Current.Count > 0 ? Current() : null;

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

        var reopened = end == StrokeEnd.Start ? stroke.Reversed() : stroke;
        Do(new StrokeReopened(stroke, reopened, index) { OwnLevel = stroke.Level }, stroke.Bed);
    }

    public void FinishStroke()
    {
        if (_content.Current.Count > 0)
        {
            var stroke = Current();
            Do(new StrokeFinished(stroke, _rules.Keeps(stroke)));
        }
    }

    /// <summary>Takes in a withdrawn or rejected plan, as new strokes and a single step (rule 8).</summary>
    public void Return(IReadOnlyList<PlanStroke> strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        if (strokes.Count > 0)
        {
            var level = _history.Levels.NeedsReturned
                ? strokes.LastOrDefault(stroke => stroke.Level is not null)?.Level
                : null;
            Do(new PlanReturned([.. strokes]) { OwnLevel = level });
        }
    }

    /// <summary>The level of the area in progress and of the next, in units of elevation; null while no area put
    /// any.</summary>
    public int? Level => _history.Levels.InForce?.Value;

    /// <summary>Changes the level in force, which is a step (rule 6). Without one it does nothing.</summary>
    public void ChangeLevel(int level)
    {
        if (_history.Levels.InForce is { } present)
        {
            Do(new LevelChanged(present.Source, level));
        }
    }

    /// <summary>The intake and slope of the ditch in progress and of the next; null while no sub-tool gives any.
    /// </summary>
    internal StrokeBed? Bed => _history.Bed;

    /// <summary>Changes the intake and slope in force: a step, or with an empty plan only what the next stroke takes.
    /// </summary>
    internal void ChangeBed(StrokeBed bed)
    {
        if (HasContent)
        {
            Do(_history.BedChange(bed));
            return;
        }

        _history.ChooseBed(bed);
        Version++;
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

    public void Undo() => Changed(_history.Undo());

    public void Redo() => Changed(_history.Redo());

    public bool TryStepBack()
    {
        var undone = _history.UndoLastPoint();
        Changed(undone);
        return undone;
    }

    // The selection arrives with the sub-tools that have it.
    public void ReleaseSelectionAndGesture() => ArmedControl = null;

    /// <returns>True if there was a gesture armed, which is dropped.</returns>
    internal bool TryCancelGesture()
    {
        var armed = ArmedControl is not null;
        ArmedControl = null;
        return armed;
    }

    /// <summary>Empties the plan and its history; discarding is not a step.</summary>
    /// <returns>False if the plan has content and the player has not confirmed yet (rule 7).</returns>
    public bool TryDiscard(bool confirmed)
    {
        if (HasContent && !confirmed)
        {
            return false;
        }

        Changed(HasContent);
        _content.Strokes.Clear();
        _content.ClearCurrent();
        _history.Clear();
        return true;
    }

    /// <summary>The point a click there places. What runs over the faces between cells never has one on a line of the
    /// grid: two strokes that share it there would each keep to its cell and leave the face between them out. It goes a
    /// millimetre into the cell the line belongs to. A curve has to be fitted to this point.</summary>
    internal Mm2 Placed(Mm2 point) => _rules.Of(_content.CurrentSubTool ?? _rules.Active) is { NeedsAFace: true }
        ? new(OffTheLines(point.X, FarCorner?.X), OffTheLines(point.Z, FarCorner?.Z))
        : point;

    // The far edge of the map is a line with no cell beyond it.
    private static int OffTheLines(int millimetres, int? farEdge) =>
        millimetres % GridResolve.CellSizeMm != 0 ? millimetres
        : millimetres == farEdge ? millimetres - 1
        : millimetres + 1;

    private string? Place(Mm2 clicked, Anchor anchor, PlanSpan span)
    {
        var point = Placed(clicked);
        if (RefusalOf(point) is { } reason)
        {
            return reason;
        }

        Do(StepTo(point, anchor, span));
        return null;
    }

    private string? RefusalOf(Mm2 point)
    {
        if (SubTool is { } drawn && drawn != _rules.Active)
        {
            return OtherSubToolReason;
        }

        return _content.Current.Count > 0 && IsTooClose(_content.Current[^1], point)
            ? JunctionLimits.NodeSpacingReason
            : null;
    }

    // Called for its check alone: the limit of half the chord is written only there.
    private static void CheckHalfTurn(Mm2 start, FittedPart part) =>
        _ = ArcSampling.ChordCount(start, part.End, part.Primitive.SagittaMm);

    // The stroke in progress as it is: until it is finished, an area has the level in force and a ditch the intake and
    // the slope.
    private PlanStroke Current()
    {
        var stroke = _content.CurrentStroke();
        var rule = _rules.Of(stroke.SubTool);
        if (rule?.FirstBed is not null && Bed is { } bed)
        {
            stroke = stroke.WithBed(bed);
        }

        return rule?.Area is null ? stroke : stroke.WithLevel(Level);
    }

    // The second point of a stroke fixes its size; a later one under another size cuts it (rule 6), or sizes it whole
    // while finishing it would drop it: a cut never leaves in the plan what finishing does not. The cut waits for the
    // click, so that changing an option alone never leaves a stroke of one point.
    private IPlanStep StepTo(Mm2 point, Anchor anchor, PlanSpan span)
    {
        if (_content.Current.Count == 0)
        {
            return FirstPoint(point, anchor);
        }

        var subTool = _content.CurrentSubTool;
        var size = _rules.Of(subTool)?.Size?.Invoke();
        if (size is null || size == _content.CurrentSize)
        {
            return new PointPlaced(point, anchor, span) { SubTool = subTool };
        }

        var sized = new PointPlaced(point, anchor, span, size)
        {
            SubTool = subTool,
            SizeBefore = _content.CurrentSize,
        };
        var drawn = Current();
        return _rules.Keeps(drawn) ? new StrokeCut(drawn, sized) : sized;
    }

    // The first point of an empty plan also puts the level of an area.
    private PointPlaced FirstPoint(Mm2 point, Anchor anchor)
    {
        var subTool = _rules.Active;
        var level = HasContent ? null : _rules.Of(subTool)?.Area?.GroundLevel(point);
        return new(point, anchor, new PlanSpan { Footbridge = NewFootbridge() }) { SubTool = subTool, OwnLevel = level };
    }

    // What the stroke is, is fixed here: the sub-tool chosen afterwards does not change it (story 110).
    private StrokeFootbridge? NewFootbridge() => Footbridges is { } drawing && drawing.IsActive()
        ? new(drawing.EndHeightMm, drawing.EndHeightMm, drawing.GroundTenthMm)
        : null;

    /// <param name="bed">The intake and slope the step puts of its own; null when none.</param>
    private void Do(IPlanStep step, StrokeBed? bed = null)
    {
        _history.Do(step, bed);

        // A plan that comes back leaves the stroke in progress, and so its gesture, as they were (rule 8).
        ArmedControl = step is PlanReturned ? ArmedControl : null;
        Version++;
    }

    // What was armed hung from the stroke as it was.
    private void Changed(bool changed)
    {
        if (changed)
        {
            ArmedControl = null;
            Version++;
        }
    }

    private bool IsTooClose(Mm2 last, Mm2 point)
    {
        long x = point.X - last.X;
        long z = point.Z - last.Z;
        return (x * x) + (z * z) < _minSpacingSquared;
    }

    internal static Mm2 ToMillimetres(double xMetres, double zMetres) =>
        new(ToMillimetres(xMetres), ToMillimetres(zMetres));

    private static int ToMillimetres(double metres) =>
        checked((int)Math.Round(metres * MillimetresPerMetre, MidpointRounding.AwayFromZero));
}
