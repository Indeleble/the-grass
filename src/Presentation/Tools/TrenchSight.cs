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

/// <summary>What is drawn of the trench plan: its marks, the pieces of its bands and its warnings.</summary>
public sealed record TrenchDrawing(
    IReadOnlyList<PlanMark> Marks, PlanPieceSet Pieces, IReadOnlyList<TrenchWarning> Warnings)
{
    /// <summary>The plan is that of another tool than the open one: all but its text is drawn faint.</summary>
    public bool IsPending { get; init; }
}

/// <summary>
/// What the terrain tool shows of a trench while it excavates (story 088c): the plan as <see cref="TrenchMarks"/> draws
/// it, its warnings, the ghost up to the cursor and the width and depth next to it. It gives each only when it changes.
/// </summary>
public sealed class TrenchSight(
    ToolSelector selector, GridShape shape, TerrainTool tool, ITextCatalogue catalogue, QuantityFormatter quantities)
{
    private readonly ToolSelector _selector = selector;
    // Universal unit conversions, and the decimals the label shows of the width and the depth (story 088c).
    private const int MillimetresPerMetre = 1000;
    private const int WidthDecimals = 1;
    private const int DepthDecimals = 2;
    private const string MetreSymbol = "m";

    // A separator of two quantities, the same in every language: it is not a text of the player.
    private const string SizeSeparator = " · ";

    private static readonly TextKey UndugKey = TerrainRejectionTexts.Of(TerraformingPlanEvaluator.SegmentNotExcavated);

    private readonly TrenchMarks _marks = new(shape);
    private PreviewResult? _result;
    private bool _stale = true;
    private int _drawnVersion = -1;
    private (int Version, Mm2 Cursor)? _drawnGhost;
    private (int WidthMm, int Depth, string Text)? _size;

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

    // With no tool open no unconfirmed plan is seen (layout tools, rule 7); the plan itself stays.
    private bool Excavates => _selector.Active is not null && tool.Options.SubTool == SubTool.Excavate;

    /// <summary>What the preview answered for the plan; null while it calculates.</summary>
    public void ShowResult(PreviewResult? result) => (_result, _stale) = (result, true);

    /// <summary>Everything written has to be written again: the language changed.</summary>
    public void Refresh() => (_stale, _size) = (true, null);

    /// <summary>The plan to draw, empty with another sub-tool; null while what is drawn is still right.</summary>
    public TrenchDrawing? TakeDrawing()
    {
        var version = Excavates ? tool.Plan.Version : -1;
        if (!_stale && version == _drawnVersion)
        {
            return null;
        }

        (_stale, _drawnVersion) = (false, version);
        IEnumerable<PlanStroke> strokes = Excavates ? PlanConfirmation.StrokesSeen(tool.Plan) : [];
        var result = _result?.Version == version ? _result : null;
        var set = _marks.Of(PlanOf(strokes.Where(stroke => stroke.Points.Count > 1)), result);

        // The warning of an undug stretch carries a number, which the text of a mark cannot take: it goes apart.
        var marks = set.Marks.Select(mark => mark with { Texts = [.. mark.Texts.Where(key => key != UndugKey)] });
        return new TrenchDrawing([.. marks], set.Pieces, WarningsOf(set.Marks, result));
    }

    /// <summary>The ghost from the last point to the ground under the cursor; null while it does not change.</summary>
    public PlanPieceSet? TakeGhost(Vector3? ground)
    {
        (int Version, Mm2 Cursor)? wanted = Excavates && ground is { } point && tool.Plan.CurrentStroke.Count > 0
            ? (tool.Plan.Version, new Mm2(ToMillimetres(point.X), ToMillimetres(point.Z)))
            : null;
        if (wanted == _drawnGhost)
        {
            return null;
        }

        _drawnGhost = wanted;
        // The ghost is what is about to be drawn: a stroke of the last point alone, so it takes the size in force.
        return wanted is { } ghost
            ? _marks.Ghost(PlanOf([new PlanStroke([tool.Plan.CurrentStroke[^1]])]), ghost.Cursor)
            : PlanPieceSet.Empty;
    }

    private static int ToMillimetres(float metres) => (int)MathF.Round(metres * MillimetresPerMetre);

    private static Vector2 MiddleOf(IReadOnlyList<Vector2> points) =>
        Vector2.Lerp(points[(points.Count - 1) / 2], points[points.Count / 2], 0.5f);

    private TerraformingPlan PlanOf(IEnumerable<PlanStroke> strokes) => new(
        TerraformingAction.Excavate,
        TerraformingForm.Line,
        [.. strokes.Select(tool.Trench.StrokeOf)]);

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
