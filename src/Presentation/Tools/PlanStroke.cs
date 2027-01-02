using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>
/// Which end of a part is the join of the two parts of one curve: a point the tool put, where the player did not click.
/// </summary>
public enum CurveJoin
{
    None,
    AtStart,
    AtEnd,
}

/// <summary>The line or arc from one point of a plan stroke to the next, as the tool resolved it (ADR-0016 D3).</summary>
/// <param name="IsAdjusted">The part leaves what the player asked for to keep the minimum radius.</param>
public readonly record struct PlanSpan(Primitive Primitive, bool IsAdjusted = false, CurveJoin Join = CurveJoin.None)
{
    public bool IsArc => Primitive.SagittaMm != 0;

    /// <summary>The footbridge the stroke lays, which only the first point of a stroke says; null in a road.</summary>
    public StrokeFootbridge? Footbridge { get; init; }

    /// <summary>The same part walked the other way: an arc bends to the other side of the way, and its ends swap.
    /// </summary>
    public PlanSpan Reversed() => this with
    {
        Primitive = new Primitive(-Primitive.SagittaMm),
        Join = Join switch
        {
            CurveJoin.AtStart => CurveJoin.AtEnd,
            CurveJoin.AtEnd => CurveJoin.AtStart,
            _ => CurveJoin.None,
        },
    };

    /// <summary>The part of a fit; <paramref name="join"/> says which of its ends the other part of it is on.</summary>
    internal static PlanSpan Of(FittedPart part, CurveJoin join = CurveJoin.None) =>
        new(part.Primitive, part.IsAdjusted, join);
}

/// <summary>The footbridge a stroke lays: the height of each of its ends over the ground under it.</summary>
/// <param name="GroundTenthMm">The height of the ground at a point, in tenths of a millimetre.</param>
public sealed record StrokeFootbridge(int StartHeightMm, int EndHeightMm, Func<Mm2, int> GroundTenthMm)
{
    /// <summary>The same footbridge walked the other way.</summary>
    public StrokeFootbridge Reversed() =>
        this with { StartHeightMm = EndHeightMm, EndHeightMm = StartHeightMm };
}

/// <summary>What a plan lays footbridges with.</summary>
/// <param name="IsActive">Asked when a stroke starts, which fixes what it is.</param>
/// <param name="EndHeightMm">The height each end starts with over the ground.</param>
/// <param name="GroundTenthMm">The height of the ground at a point, in tenths of a millimetre.</param>
public sealed record FootbridgeDrawing(Func<bool> IsActive, int EndHeightMm, Func<Mm2, int> GroundTenthMm)
{
    /// <summary>From the height of data/ and the ground as the view samples it, both in metres.</summary>
    public static FootbridgeDrawing Over(Func<bool> isActive, double endHeightM, Func<Mm2, float> groundHeightM)
    {
        ArgumentNullException.ThrowIfNull(groundHeightM);

        return new(
            isActive,
            Rounded(endHeightM * MillimetresPerMetre),
            point => Rounded((double)groundHeightM(point) * Elevation.UnitsPerMetre));
    }

    // A unit of measure.
    private const int MillimetresPerMetre = 1000;

    private static int Rounded(double value) => checked((int)Math.Round(value, MidpointRounding.AwayFromZero));
}

/// <summary>Which end of a stroke a click is on.</summary>
public enum StrokeEnd
{
    Start,
    End,
}

/// <summary>The width and depth a stroke was drawn with, when its tool gives them.</summary>
/// <param name="Depth">In units of elevation.</param>
public readonly record struct StrokeSize(int WidthMm, int Depth);

/// <summary>The intake and slope of a stroke of a ditch.</summary>
/// <param name="IntakeDepth">Under the shore at the face of its high side, in units of elevation; null while the player
/// does not touch it: the depth of the stroke, or what meets the bed of the ditch it carries on from.</param>
public readonly record struct StrokeBed(int? IntakeDepth, Ratio Slope)
{
    /// <summary>Whether the player put or took off "at one height"; null while it is left to the ends of the ditch.
    /// </summary>
    public bool? LevelChoice { get; init; }

    /// <summary>The same slope, with the intake untouched, as a ditch that starts.</summary>
    internal StrokeBed AtItsDepth => AsNew with { IntakeDepth = null };

    /// <summary>The same intake and slope, left to the ends of a new stroke.</summary>
    internal StrokeBed AsNew => this with { LevelChoice = null };
}

/// <summary>What the strokes of a sub-tool that draws areas have.</summary>
/// <param name="MinAreaSquareMm">An area that covers less than this is not kept.</param>
/// <param name="GroundLevel">The level the first vertex of an empty plan puts, in units of elevation.</param>
public sealed record AreaRule(long MinAreaSquareMm, Func<Mm2, int> GroundLevel);

/// <summary>What a sub-tool gives the strokes drawn with it.</summary>
public sealed record StrokeRule(SubTool SubTool)
{
    /// <summary>The size of what is drawn next, which cuts the stroke when it changes; null when it has none.</summary>
    public Func<StrokeSize>? Size { get; init; }

    /// <summary>The intake and slope before the player changes them. From then on the plan says those in force, which
    /// the stroke in progress takes whole and a finished one keeps; null when it has none.</summary>
    public StrokeBed? FirstBed { get; init; }

    /// <summary>Null when the sub-tool draws lines.</summary>
    public AreaRule? Area { get; init; }

    /// <summary>A straight line that crosses no face between cells is not kept: what the sub-tool builds runs over
    /// them.</summary>
    public bool NeedsAFace { get; init; }
}

/// <summary>The rules of the sub-tools that draw on a plan, and which of them is active.</summary>
internal sealed class StrokeRules
{
    private const int FewestPointsOfALine = 2;

    private readonly Dictionary<SubTool, StrokeRule> _rules = [];
    private SubTool? _first;

    public Func<SubTool>? Follow { get; set; }

    /// <summary>Null in a plan without rules.</summary>
    public SubTool? Active => Follow?.Invoke() ?? _first;

    public void Register(StrokeRule rule)
    {
        _first ??= rule.SubTool;
        _rules[rule.SubTool] = rule;
    }

    public StrokeRule? Of(SubTool? subTool) => subTool is { } known ? _rules.GetValueOrDefault(known) : null;

    /// <summary>Whether finishing the stroke keeps it: a line needs a part, an area enough ground.</summary>
    public bool Keeps(PlanStroke stroke)
    {
        var rule = Of(stroke.SubTool);
        if (rule?.Area is { } area)
        {
            return SimplePieces.AreaSquareMm([.. stroke.Points]) >= area.MinAreaSquareMm;
        }

        return stroke.Points.Count >= FewestPointsOfALine
            && !(rule is { NeedsAFace: true } && HasNoFaces(stroke));
    }

    // Asked of what digs it, so that a point on a line between cells is of the same cell for both. An arc is left to
    // the evaluator, which opens it first. The points of a plan are inside the map: a grid that holds them is enough.
    private static bool HasNoFaces(PlanStroke stroke)
    {
        if (stroke.HasArcs)
        {
            return false;
        }

        var drawn = new Stroke(
            stroke.Points.Select(point => new StrokePoint(point)).ToArray(),
            stroke.Spans.Select(span => span.Primitive).ToArray());
        var chain = ChannelResolve.ResolveChannel(
            drawn, CellsUpTo(stroke.Points.Max(point => point.X)), CellsUpTo(stroke.Points.Max(point => point.Z)),
            new FreeFaces());

        return chain is { Fault: ChannelFault.None, Faces.Count: 0 };
    }

    private static int CellsUpTo(int millimetres) => (millimetres / GridResolve.CellSizeMm) + 1;

    private sealed class FreeFaces : IFaceReader
    {
        public FaceUse UseOf(FaceIndex face) => FaceUse.Free;
    }
}

/// <summary>The cut a stroke was born from: which stroke it ended, and the point both share.</summary>
/// <param name="Stroke">The <see cref="PlanStroke.Key"/> of the one that was cut.</param>
internal sealed record StrokeCutFrom(object Stroke, Mm2 At);

/// <summary>A finished stroke of a plan, in whole millimetres (ADR-0016 D2).</summary>
/// <remarks>Compared by reference: two equal strokes of a plan are still two.</remarks>
public sealed class PlanStroke
{
    /// <summary>A stroke of points alone: no anchors, and a line between each two.</summary>
    public PlanStroke(IEnumerable<Mm2> points)
    {
        Points = [.. points];
        Anchors = [.. Points.Select(_ => default(Anchor))];
        Spans = [.. Points.Skip(1).Select(_ => default(PlanSpan))];
    }

    /// <param name="anchors">One per point.</param>
    /// <param name="spans">One fewer than the points: the i-th joins the points i and i + 1.</param>
    /// <exception cref="ArgumentException">The anchors or the spans do not match the points.</exception>
    public PlanStroke(IEnumerable<Mm2> points, IEnumerable<Anchor> anchors, IEnumerable<PlanSpan> spans)
    {
        Points = [.. points];
        Anchors = [.. anchors];
        Spans = [.. spans];
        if (Anchors.Count != Points.Count || Spans.Count != Math.Max(Points.Count - 1, 0))
        {
            throw new ArgumentException("A stroke has an anchor per point and a span between each two points.");
        }
    }

    /// <summary>What tells the stroke from the others once it is opened, reversed or finished again.</summary>
    internal object Key { get; init; } = new();

    /// <summary>Null in a stroke that no cut started.</summary>
    internal StrokeCutFrom? CutFrom { get; init; }

    public IReadOnlyList<Mm2> Points { get; }

    /// <summary>What each point is attached to; <c>default</c> when nothing.</summary>
    public IReadOnlyList<Anchor> Anchors { get; }

    /// <summary>One fewer than <see cref="Points"/> (none for a single point).</summary>
    public IReadOnlyList<PlanSpan> Spans { get; }

    /// <summary>Null when the tool of the plan gives no size, and in a stroke of a single point.</summary>
    public StrokeSize? Size { get; init; }

    /// <summary>Null when the sub-tool gives no intake nor slope.</summary>
    public StrokeBed? Bed { get; init; }

    /// <summary>The sub-tool the stroke was drawn with; null in a plan whose tool has a single way to draw.</summary>
    public SubTool? SubTool { get; init; }

    /// <summary>The absolute target level of an area, in units of elevation; null in a line.</summary>
    public int? Level { get; init; }

    /// <summary>Null in a road; fixed when the stroke starts.</summary>
    public StrokeFootbridge? Footbridge { get; init; }

    public bool HasArcs => Spans.Any(span => span.IsArc);

    /// <summary>The same stroke with that level.</summary>
    internal PlanStroke WithLevel(int? level) => With(level, Bed);

    /// <summary>The same stroke with that intake and slope.</summary>
    internal PlanStroke WithBed(StrokeBed bed) => With(Level, bed);

    private PlanStroke With(int? level, StrokeBed? bed) =>
        new(Points, Anchors, Spans)
        {
            Size = Size,
            Bed = bed,
            SubTool = SubTool,
            Level = level,
            Footbridge = Footbridge,
            Key = Key,
            CutFrom = CutFrom,
        };

    /// <summary>The same stroke walked the other way: points and anchors reversed, and each arc bending the other way.</summary>
    public PlanStroke Reversed() =>
        new(Points.Reverse(), Anchors.Reverse(), Spans.Reverse().Select(span => span.Reversed()))
        {
            Size = Size,
            Bed = Bed,
            SubTool = SubTool,
            Level = Level,
            Footbridge = Footbridge?.Reversed(),
            Key = Key,
            CutFrom = CutFrom,
        };
}

/// <summary>What the steps of a plan change: the finished strokes, and the one in progress with its anchors and spans.</summary>
internal sealed class PlanContent
{
    private readonly List<Anchor> _anchors = [];
    private readonly List<PlanSpan> _spans = [];
    private object _currentKey = new();

    public List<PlanStroke> Strokes { get; } = [];

    public List<Mm2> Current { get; } = [];

    /// <summary>The size of the stroke in progress, fixed once it has a part.</summary>
    public StrokeSize? CurrentSize { get; set; }

    /// <summary>The sub-tool of the first point of the stroke in progress.</summary>
    public SubTool? CurrentSubTool { get; set; }

    /// <summary>Of the stroke in progress; set by the cut that starts it.</summary>
    public StrokeCutFrom? CurrentCutFrom { get; set; }

    /// <summary>Null while the stroke in progress is a road.</summary>
    public StrokeFootbridge? CurrentFootbridge { get; private set; }

    /// <param name="span">The part from the last point; for the first point of a stroke, only its footbridge is taken.
    /// </param>
    public void Add(Mm2 point, Anchor anchor, PlanSpan span)
    {
        if (Current.Count > 0)
        {
            _spans.Add(span);
        }
        else
        {
            CurrentFootbridge = span.Footbridge;
            _currentKey = new();
        }

        Current.Add(point);
        _anchors.Add(anchor);
    }

    public void RemoveLast()
    {
        Current.RemoveAt(Current.Count - 1);
        _anchors.RemoveAt(_anchors.Count - 1);
        if (_spans.Count > 0 && _spans.Count == Current.Count)
        {
            _spans.RemoveAt(_spans.Count - 1);
        }

        if (Current.Count == 0)
        {
            CurrentFootbridge = null;
            CurrentCutFrom = null;
        }
    }

    public void Load(PlanStroke stroke)
    {
        Current.AddRange(stroke.Points);
        _anchors.AddRange(stroke.Anchors);
        _spans.AddRange(stroke.Spans);
        CurrentSize = stroke.Size;
        CurrentSubTool = stroke.SubTool;
        CurrentFootbridge = stroke.Footbridge;
        _currentKey = stroke.Key;
        CurrentCutFrom = stroke.CutFrom;
    }

    public void ClearCurrent()
    {
        Current.Clear();
        _anchors.Clear();
        _spans.Clear();
        CurrentSize = null;
        CurrentSubTool = null;
        CurrentFootbridge = null;
        CurrentCutFrom = null;
    }

    public PlanStroke CurrentStroke() => new(Current, _anchors, _spans)
    {
        Size = CurrentSize,
        SubTool = CurrentSubTool,
        Footbridge = CurrentFootbridge,
        Key = _currentKey,
        CutFrom = CurrentCutFrom,
    };
}
