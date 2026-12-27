using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Numerics;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Presentation.Tools;

/// <summary>A run of the elevation of a wall with the class it shows.</summary>
public sealed record WallSpan(PlanMarkClass Class, ImmutableArray<WallStation> Stations);

/// <summary>The elevation of the wall plan.</summary>
public sealed record WallElevation(ImmutableArray<WallSpan> Spans)
{
    /// <summary>The plan is that of another tool than the open one: it is drawn faint.</summary>
    public bool IsPending { get; init; }
}

/// <summary>
/// What is shown of the elevation of a wall plan (story 088d3a), with the visibility of the band of a trench: seen
/// while the terrain tool is open, pending while another is, and with the ghost up to the cursor while it raises a wall.
/// It gives it only when it changes.
/// </summary>
public sealed class WallSight(ToolSelector selector, TerrainTool tool, WallGround ground)
{
    // A unit of measure.
    private const float MillimetresPerMetre = 1000f;

    private static readonly string TooHighCode = WorkOrderRejections.IdOf(WorkOrderRejections.WallTooHigh)!;

    private readonly ToolSelector _selector = selector;
    private readonly TerrainTool _tool = tool;
    private readonly WallGround _ground = ground;

    private PreviewResult? _result;
    private bool _stale = true;
    private (int Version, bool Pending, Mm2? Cursor) _drawn;
    private bool _drawnEmpty;

    /// <summary>What the preview answered for the plan; null while it calculates.</summary>
    public void ShowResult(PreviewResult? result) => (_result, _stale) = (result, true);

    /// <summary>The ground has changed: what is drawn has to be measured again.</summary>
    public void Refresh() => _ = _stale;

    /// <summary>The ghost up to the ground under the cursor; null while what is drawn is still right.</summary>
    public WallElevation? TakeGhost(Vector3? cursor) => _stale && cursor is null ? null : null;

    /// <summary>The strokes of the plan; null while what is drawn is still right.</summary>
    public WallElevation? TakeDrawing() => Take(null);

    private WallElevation? Take(Vector3? cursor)
    {
        // With no tool open no unconfirmed plan is seen (layout tools, rule 7).
        var version = _selector.Active is null ? -1 : _tool.Plan.Version;
        var pending = _selector.Active is { } active && active != ToolKind.Terrain;
        var wanted = (version, pending, Cursor: GhostEnd(cursor));
        if (!_stale && wanted == _drawn)
        {
            return null;
        }

        (_stale, _drawn) = (false, wanted);
        var elevation = new WallElevation(Spans(wanted.Cursor)) { IsPending = pending };
        var empty = elevation.Spans.IsEmpty;
        if (empty && _drawnEmpty)
        {
            return null;
        }

        _drawnEmpty = empty;
        return elevation;
    }

    // Where the ghost ends; null with none.
    private Mm2? GhostEnd(Vector3? cursor) =>
        cursor is { } point
        && _selector.Active == ToolKind.Terrain && _tool.Options.SubTool == SubTool.Wall
        && (_tool.Plan.SubTool ?? SubTool.Wall) == SubTool.Wall && _tool.Plan.CurrentStroke.Count > 0
            ? new Mm2(ToMillimetres(point.X), ToMillimetres(point.Z))
            : null;

    private static int ToMillimetres(float metres) => (int)MathF.Round(metres * MillimetresPerMetre);

    private ImmutableArray<WallSpan> Spans(Mm2? ghostEnd)
    {
        if (_selector.Active is null || _tool.Wall is not { } wall || _tool.Plan.SubTool != SubTool.Wall)
        {
            return [];
        }

        // What is evaluated, so that the parts of the answer are those of the strokes drawn.
        List<IReadOnlyList<Mm2>> strokes =
            [.. PlanConfirmation.StrokesSeen(_tool.Plan).Where(_tool.Plan.WouldKeep).Select(stroke => stroke.Points)];
        IReadOnlyList<Mm2>? ghost = ghostEnd is { } end ? [_tool.Plan.CurrentStroke[^1], end] : null;
        if ((strokes.FirstOrDefault() ?? ghost) is not { } first)
        {
            return [];
        }

        var crown = WallProfile.CrownOf(first[0], wall.Height, _ground);
        var classOf = ClassOfAnswer();
        IEnumerable<WallSpan> SpansOf(IReadOnlyList<Mm2> line, Func<bool, PlanMarkClass> markOf) =>
            WallProfile.Sample(line, crown, _ground, wall.MaxHeight)
                .Select(run => new WallSpan(markOf(run.IsTooHigh), run.Stations));

        var spans = strokes.SelectMany(line => SpansOf(line, classOf));

        // [PREGUNTA: aplicada la recomendada] The ghost is not evaluated: it says nothing but what passes the height,
        // which the profile knows by itself.
        return ghost is null
            ? [.. spans]
            : [.. spans, .. SpansOf(ghost, tooHigh => tooHigh ? PlanMarkClass.NotBuildable : PlanMarkClass.Unknown)];
    }

    // The class of a panel by whether it is too high, as the answer about the plan as it is now says.
    private Func<bool, PlanMarkClass> ClassOfAnswer()
    {
        var evaluation = _result?.Version == _tool.Plan.Version ? _result.Evaluation : null;
        if (evaluation is null)
        {
            return _ => PlanMarkClass.Unknown;
        }

        var rejected = evaluation.Parts.Where(part => part.Class == PlanPartClass.NotBuildable).ToList();
        if (rejected.Count == 0)
        {
            return _ => PlanMarkClass.Buildable;
        }

        // [PREGUNTA: aplicada la recomendada] With any other reason as well, the whole wall is not buildable.
        var onlyTooHigh = rejected.SelectMany(part => part.Reasons).All(reason => reason.Code == TooHighCode);
        return tooHigh => tooHigh || !onlyTooHigh ? PlanMarkClass.NotBuildable : PlanMarkClass.Buildable;
    }
}
