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
    private (int Version, bool Pending) _drawn;
    private bool _drawnEmpty;
    private (int Version, Mm2 Cursor)? _drawnGhost;
    private bool _ghostStale;

    /// <summary>What the preview answered for the plan; null while it calculates.</summary>
    public void ShowResult(PreviewResult? result) => (_result, _stale) = (result, true);

    /// <summary>The ground has changed: what is drawn has to be measured again.</summary>
    public void Refresh() => (_stale, _ghostStale) = (true, true);

    /// <summary>The strokes of the plan; null while what is drawn is still right.</summary>
    public WallElevation? TakeDrawing()
    {
        // With no tool open no unconfirmed plan is seen (layout tools, rule 7).
        var version = _selector.Active is null ? -1 : _tool.Plan.Version;
        var pending = _selector.Active is { } active && active != ToolKind.Terrain;
        var wanted = (version, pending);
        if (!_stale && wanted == _drawn)
        {
            return null;
        }

        (_stale, _drawn) = (false, wanted);
        var elevation = new WallElevation(PlacedSpans()) { IsPending = pending };
        var empty = elevation.Spans.IsEmpty;
        if (empty && _drawnEmpty)
        {
            return null;
        }

        _drawnEmpty = empty;
        return elevation;
    }

    /// <summary>
    /// The ghost up to the ground under the cursor, empty when it goes; null while what is drawn is still right.
    /// </summary>
    public WallElevation? TakeGhost(Vector3? cursor)
    {
        (int Version, Mm2 Cursor)? wanted = GhostEnd(cursor) is { } end ? (_tool.Plan.Version, end) : null;
        var stale = _ghostStale && wanted is not null;
        if (!stale && wanted == _drawnGhost)
        {
            return null;
        }

        (_ghostStale, _drawnGhost) = (false, wanted);
        return new WallElevation(wanted is { } ghost ? GhostSpans(ghost.Cursor) : []);
    }

    // Where the ghost ends; null with none.
    private Mm2? GhostEnd(Vector3? cursor) =>
        cursor is { } point && _tool.Wall is not null
        && _selector.Active == ToolKind.Terrain && _tool.Options.SubTool == SubTool.Wall
        && (_tool.Plan.SubTool ?? SubTool.Wall) == SubTool.Wall && _tool.Plan.CurrentStroke.Count > 0
            ? new Mm2(ToMillimetres(point.X), ToMillimetres(point.Z))
            : null;

    private static int ToMillimetres(float metres) => (int)MathF.Round(metres * MillimetresPerMetre);

    // What is evaluated, so that the parts of the answer are those of the strokes drawn.
    private List<IReadOnlyList<Mm2>> PlacedStrokes() =>
        [.. PlanConfirmation.StrokesSeen(_tool.Plan).Where(_tool.Plan.WouldKeep).Select(stroke => stroke.Points)];

    private ImmutableArray<WallSpan> PlacedSpans()
    {
        if (_selector.Active is null || _tool.Wall is not { } wall || _tool.Plan.SubTool != SubTool.Wall)
        {
            return [];
        }

        var strokes = PlacedStrokes();
        if (strokes.Count == 0)
        {
            return [];
        }

        var crown = WallProfile.CrownOf(strokes[0][0], wall.Height, _ground);
        var runs = strokes.SelectMany(stroke => WallProfile.Sample(stroke, crown, _ground, wall.MaxHeight));
        var classOf = ClassOfAnswer();
        return [.. runs.Select(run => new WallSpan(classOf(run.IsTooHigh), run.Stations))];
    }

    // [PREGUNTA: aplicada la recomendada] The ghost is not evaluated: it says nothing but what passes the height,
    // which the profile knows by itself.
    private ImmutableArray<WallSpan> GhostSpans(Mm2 end)
    {
        var wall = _tool.Wall!;
        var from = _tool.Plan.CurrentStroke[^1];
        var first = PlacedStrokes().FirstOrDefault()?[0] ?? from;
        var crown = WallProfile.CrownOf(first, wall.Height, _ground);
        return [.. WallProfile.Sample([from, end], crown, _ground, wall.MaxHeight)
            .Select(run => new WallSpan(
                run.IsTooHigh ? PlanMarkClass.NotBuildable : PlanMarkClass.Unknown, run.Stations))];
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
