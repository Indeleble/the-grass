using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>A warning written over the trench, at a point of the map in metres.</summary>
public sealed record TrenchWarning(Vector2 Metres, string Text);

/// <summary>What is drawn of the terrain plan: its marks, the pieces of its bands or areas and its warnings.</summary>
public sealed record TrenchDrawing(
    IReadOnlyList<PlanMark> Marks, PlanPieceSet Pieces, IReadOnlyList<TrenchWarning> Warnings)
{
    /// <summary>The plan is that of another tool than the open one: all but its text is drawn faint.</summary>
    public bool IsPending { get; init; }
}

/// <summary>
/// What is shown of a terrain plan (stories 088c and 089b3): the plan as <see cref="TrenchMarks"/> draws it and its
/// warnings while the terrain tool is open, faint and pending while another is (story 096); while it excavates, fills
/// or raises a wall, the ghost up to the cursor; and next to it the width and depth of the trench, the level of the fill
/// or the height of the wall (story 088d2). It gives each only when it changes.
/// </summary>
public sealed class TrenchSight(
    ToolSelector selector, GridShape shape, TerrainTool tool, ITextCatalogue catalogue, QuantityFormatter quantities)
{
    private readonly ToolSelector _selector = selector;
    // Universal unit conversions, and the decimals the label shows of the width and the depth (story 088c).
    private const int MillimetresPerMetre = 1000;
    private const int WidthDecimals = 1;
    private const int DepthDecimals = 2;
    private const int LevelDecimals = 2;
    private const int HeightDecimals = 2;
    private const string MetreSymbol = "m";

    // A separator of two quantities, the same in every language: it is not a text of the player.
    private const string SizeSeparator = " · ";

    private static readonly TextKey UndugKey = TerrainRejectionTexts.Of(TerraformingPlanEvaluator.SegmentNotExcavated);

    private readonly TrenchMarks _marks = new(shape);
    private PreviewResult? _result;
    private bool _stale = true;
    private bool _ghostStale;
    private (int Version, bool Pending) _drawn = (-1, false);
    private (int Version, Mm2? Cursor, PlanMarkClass Class)? _drawnGhost;
    private (int WidthMm, int Depth, string Text)? _size;
    private (int Level, string Text)? _level;
    private (int Height, string Text)? _height;

    // The class of the last answer about the area in progress, which its ghost keeps while the next one is calculated.
    private PlanMarkClass _areaClass = PlanMarkClass.Unknown;

    // A ghost of an area is shown: it takes the place of the pieces of the area in progress, so they are not darkened.
    private bool _ghostOfArea;

    /// <summary>The width and depth of the next trench, written once while they do not change.</summary>
    public string SizeText
    {
        get
        {
            var (widthMm, depth) = (tool.Trench.WidthMm, tool.Trench.Depth);
            if (_size is not { } size || size.WidthMm != widthMm || size.Depth != depth)
            {
                var width = new Quantity((decimal)widthMm / MillimetresPerMetre, MetreSymbol, WidthDecimals);
                var down = new Quantity((decimal)depth / Elevation.UnitsPerMetre, MetreSymbol, DepthDecimals);
                _size = (widthMm, depth, string.Join(SizeSeparator, quantities.Format(width), quantities.Format(down)));
            }

            return _size.Value.Text;
        }
    }

    /// <summary>The target level written next to the cursor while filling; null when there is none to write.</summary>
    public string? LevelText(Vector3 ground)
    {
        if (!Fills)
        {
            return null;
        }

        // Before the first vertex, what that vertex would put.
        var level = tool.Fill!.Level ?? tool.Fill.GroundLevelAt(CursorOf(ground));
        if (_level is not { } written || written.Level != level)
        {
            var metres = new Quantity((decimal)level / Elevation.UnitsPerMetre, MetreSymbol, LevelDecimals);
            _level = (level, quantities.Format(metres));
        }

        return _level.Value.Text;
    }

    /// <summary>What is written next to the cursor over this ground; null when there is nothing to write.</summary>
    public string? CursorText(Vector3 ground) =>
        LevelText(ground) ?? (Excavates ? SizeText : RaisesWall ? HeightText : null);

    // The height of the wall, written once while it does not change.
    private string HeightText
    {
        get
        {
            var height = tool.Wall!.Height;
            if (_height is not { } written || written.Height != height)
            {
                var metres = new Quantity((decimal)height / Elevation.UnitsPerMetre, MetreSymbol, HeightDecimals);
                _height = (height, quantities.Format(metres));
            }

            return _height.Value.Text;
        }
    }

    // With no tool open no unconfirmed plan is seen (layout tools, rule 7); the plan itself stays.
    private bool Seen => _selector.Active is not null;

    // Rule 7 too: the plan of another tool than the open one is faint and only says that it is pending.
    private bool Pending => _selector.Active is { } active && active != ToolKind.Terrain;

    private bool Excavates => Draws(SubTool.Excavate);

    private bool Fills => tool.Fill is not null && Draws(SubTool.Fill);

    private bool RaisesWall => tool.Wall is not null && Draws(SubTool.Wall);

    // With a pending plan of the other sub-tool the clicks are ignored: nothing is about to be drawn.
    private bool Draws(SubTool subTool) => _selector.Active == ToolKind.Terrain && tool.Options.SubTool == subTool
        && (tool.Plan.SubTool ?? subTool) == subTool;

    /// <summary>What the preview answered for the plan; null while it calculates.</summary>
    public void ShowResult(PreviewResult? result) => (_result, _stale) = (result, true);

    /// <summary>Everything written has to be written again: the language changed.</summary>
    public void Refresh() => (_stale, _size, _level, _height) = (true, null, null, null);

    /// <summary>The ground has changed: the plan and the ghost have to be given again, to be laid on it anew.</summary>
    public void GroundChanged()
    {
        (_stale, _ghostStale) = (true, true);
        _marks.Forget();
    }

    /// <summary>The plan to draw, empty with no tool open; null while what is drawn is still right.</summary>
    public TrenchDrawing? TakeDrawing()
    {
        var wanted = (Version: Seen ? tool.Plan.Version : -1, Pending);
        if (!_stale && wanted == _drawn)
        {
            return null;
        }

        (_stale, _drawn) = (false, wanted);
        // What is evaluated, so that the parts of the answer are those of the strokes drawn.
        PlanStroke[] strokes = Seen ? [.. PlanConfirmation.StrokesSeen(tool.Plan).Where(tool.Plan.WouldKeep)] : [];
        var result = _result?.Version == wanted.Version ? _result : null;
        var area = AreaInProgress(strokes);
        var set = tool.PlanOf(strokes) is { } plan
            ? _marks.Of(plan, result, _ghostOfArea ? area : -1)
            : TrenchMarkSet.Empty;
        RememberClass(area, set.Marks, result);
        return wanted.Pending
            ? new TrenchDrawing(PlanMarkModel.AsPending(set.Marks), set.Pieces, []) { IsPending = true }
            : new TrenchDrawing(WithoutUndug(set.Marks), set.Pieces, WarningsOf(set.Marks, result));
    }

    // Its place among the strokes drawn, the last one; -1 when there is none.
    private int AreaInProgress(PlanStroke[] strokes) =>
        tool.Plan.CurrentPlanStroke is { } current && TerrainTool.IsArea(current) && tool.Plan.WouldKeep(current)
            ? strokes.Length - 1
            : -1;

    private void RememberClass(int area, IReadOnlyList<PlanMark> marks, PreviewResult? result)
    {
        if (area < 0)
        {
            _areaClass = PlanMarkClass.Unknown;
        }
        else if (result is not null)
        {
            _areaClass = marks[area].Class;
        }
    }

    // The warning of an undug stretch carries a number, which the text of a mark cannot take: it goes apart.
    private static List<PlanMark> WithoutUndug(IReadOnlyList<PlanMark> marks) =>
        [.. marks.Select(mark => mark with { Texts = [.. mark.Texts.Where(key => key != UndugKey)] })];

    /// <summary>The ghost up to the ground under the cursor (<see cref="TrenchMarks.Ghost"/>), or without cursor the
    /// sides of an area that is not drawn otherwise; null while it does not change.</summary>
    public PlanPieceSet? TakeGhost(Vector3? ground)
    {
        var fills = Fills;
        var wanted = WantedGhost(ground, fills);
        var stale = _ghostStale && wanted is not null;
        if (!stale && wanted == _drawnGhost)
        {
            return null;
        }

        (_ghostStale, _drawnGhost) = (false, wanted);
        var pieces = wanted is { } ghost ? GhostTo(ghost.Cursor, ghost.Class) : PlanPieceSet.Empty;
        var ofArea = fills && !pieces.Pieces.IsEmpty;
        (_stale, _ghostOfArea) = (_stale || ofArea != _ghostOfArea, ofArea);
        return pieces;
    }

    private (int Version, Mm2? Cursor, PlanMarkClass Class)? WantedGhost(Vector3? ground, bool fills)
    {
        if ((!fills && !Excavates && !RaisesWall) || tool.Plan.CurrentStroke.Count == 0)
        {
            return null;
        }

        Mm2? cursor = ground is { } point ? CursorOf(point) : null;
        return cursor is null && !(fills && HasUnkeptSides())
            ? null
            : (tool.Plan.Version, cursor, fills ? _areaClass : PlanMarkClass.Unknown);
    }

    // An area with sides that the drawing leaves out, as it would not be kept.
    private bool HasUnkeptSides() =>
        tool.Plan.CurrentStroke.Count > 1 && !tool.Plan.WouldKeep(tool.Plan.CurrentPlanStroke!);

    // A line is drawn from a stroke of the last point alone, so a trench takes the size in force; an area, from all of
    // it.
    private PlanPieceSet GhostTo(Mm2? cursor, PlanMarkClass markClass)
    {
        var stroke = Fills
            ? tool.Plan.CurrentPlanStroke!
            : new PlanStroke([tool.Plan.CurrentStroke[^1]]) { SubTool = tool.Plan.SubTool };
        var plan = tool.PlanOf([stroke])!;
        var areaWidthMm = tool.Fill?.MinWidthMm ?? 0;
        return cursor is { } end
            ? _marks.Ghost(plan, end, markClass, areaWidthMm)
            : _marks.TracedSides(plan, markClass, areaWidthMm);
    }

    private static Mm2 CursorOf(Vector3 ground) => new(ToMillimetres(ground.X), ToMillimetres(ground.Z));

    private static int ToMillimetres(float metres) => (int)MathF.Round(metres * MillimetresPerMetre);

    private static Vector2 MiddleOf(IReadOnlyList<Vector2> points) =>
        Vector2.Lerp(points[(points.Count - 1) / 2], points[points.Count / 2], 0.5f);

    // The parts of the answer are those of the strokes of the plan, in their order.
    private List<TrenchWarning> WarningsOf(IReadOnlyList<PlanMark> marks, PreviewResult? result)
    {
        var warnings = new List<TrenchWarning>();
        var parts = result?.Evaluation?.Parts;
        for (var part = 0; part < marks.Count && part < (parts?.Count ?? 0); part++)
        {
            foreach (var reason in parts![part].Reasons)
            {
                if (reason.Code == TerraformingPlanEvaluator.SegmentNotExcavated)
                {
                    var text = catalogue.Format(UndugKey, TextArguments.Of(("surface", reason.Parameters[0])));
                    warnings.Add(new TrenchWarning(MiddleOf(marks[part].Metres), text));
                }
            }
        }

        return warnings;
    }
}
