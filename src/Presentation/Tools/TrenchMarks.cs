using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What is drawn of a trench plan: one mark per stroke and the pieces of its bands.</summary>
public sealed record TrenchMarkSet(IReadOnlyList<PlanMark> Marks, PlanPieceSet Pieces);

/// <summary>
/// What the drawing of a trench shows (story 098): the band of each stroke as wide as asked
/// (<see cref="StrokeBand.Outline"/>), cut to the map, with the class of the part of the stroke. The grid does not show
/// (D37): the command digs the cells of the band (<see cref="StrokeBand.Cells"/>), which may stick out of it or fall
/// short. Where two bands overlap, the pieces do too. The same set is given while the plan and the answer do not
/// change, so the drawing does not ask for the mesh again.
/// </summary>
public sealed class TrenchMarks(GridShape shape)
{
    private static readonly TextKey CalculatingKey = new("tools.status.calculating");
    private static readonly TextKey QueryFailedKey = new("tools.status.query_failed");

    private (TerraformingPlan Plan, PreviewResult? Result, TrenchMarkSet Set)? _last;

    /// <param name="result">What the preview answered; null while it calculates.</param>
    public TrenchMarkSet Of(TerraformingPlan plan, PreviewResult? result)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (_last is { } last && ReferenceEquals(last.Result, result) && last.Plan.Equals(plan))
        {
            return last.Set;
        }

        var set = Build(plan, result);
        _last = (plan, result, set);
        return set;
    }

    /// <summary>
    /// The band from the last point of the last stroke to the cursor, of no known class; none without a stroke in
    /// progress or with the cursor on that point. It is not evaluated (story 088b3).
    /// </summary>
    public PlanPieceSet Ghost(TerraformingPlan plan, Mm2 cursor)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Strokes.IsDefaultOrEmpty || plan.Strokes[^1].Points.IsDefaultOrEmpty)
        {
            return PlanPieceSet.Empty;
        }

        var stroke = plan.Strokes[^1];
        var builder = new PieceSetBuilder();
        builder.Add(BandOf(stroke with { Points = [stroke.Points[^1], cursor], WidthMm = plan.Strokes[0].WidthMm }), PlanMarkClass.Unknown);
        return builder.ToSet();
    }

    private TrenchMarkSet Build(TerraformingPlan plan, PreviewResult? result)
    {
        var strokes = plan.Strokes.IsDefault ? [] : plan.Strokes;
        var marks = new List<PlanMark>(strokes.Length);
        var builder = new PieceSetBuilder();
        for (var part = 0; part < strokes.Length; part++)
        {
            var (markClass, texts) = ClassAndTexts(part, result);
            marks.Add(new PlanMark(markClass, texts, [.. strokes[part].Points.Select(PlanCut.MetresOf)]));
            builder.Add(BandOf(strokes[part] with { WidthMm = strokes[0].WidthMm }), markClass);
        }

        return new TrenchMarkSet(marks, builder.ToSet());
    }

    private Mm2[][] BandOf(TerraformingStroke stroke) => stroke.WidthMm <= 0 || stroke.Points.IsDefaultOrEmpty
        ? []
        : StrokeBand.Outline(stroke.Points.AsMemory(), stroke.WidthMm, shape);

    // An answer that is missing, or has no part for the stroke, leaves it of no known class.
    private static (PlanMarkClass Class, IReadOnlyList<TextKey> Texts) ClassAndTexts(int part, PreviewResult? result)
    {
        if (result is null)
        {
            return (PlanMarkClass.Unknown, [CalculatingKey]);
        }

        if (result.Evaluation is null)
        {
            return (PlanMarkClass.Unknown, [QueryFailedKey]);
        }

        if (part >= result.Evaluation.Parts.Count)
        {
            return (PlanMarkClass.Unknown, []);
        }

        var planPart = result.Evaluation.Parts[part];
        return (PlanCut.ClassOf(planPart.Class), [.. planPart.Reasons.Select(reason => TerrainRejectionTexts.Of(reason.Code))]);
    }
}

/// <summary>Collects the pieces, over one list of vertices they share by index, and the border only one piece has.</summary>
internal sealed class PieceSetBuilder
{
    private readonly List<PlanPointMm> _vertices = [];
    private readonly Dictionary<PlanPointMm, int> _indexOf = [];
    private readonly List<PlanPiece> _pieces = [];

    public void Add(Mm2[][] rings, PlanMarkClass markClass)
    {
        foreach (var ring in rings)
        {
            _pieces.Add(new PlanPiece(markClass, [.. ring.Select(point => IndexOf(new PlanPointMm(point.X, point.Z)))]));
        }
    }

    public PlanPieceSet ToSet() =>
        _pieces.Count == 0 ? PlanPieceSet.Empty : new PlanPieceSet([.. _vertices], [.. _pieces], BorderOf());

    private int IndexOf(PlanPointMm point)
    {
        if (!_indexOf.TryGetValue(point, out var index))
        {
            index = _vertices.Count;
            _vertices.Add(point);
            _indexOf[point] = index;
        }

        return index;
    }

    // An edge two pieces walk in opposite ways is inside the drawing; the others are its border.
    private ImmutableArray<PlanEdge> BorderOf()
    {
        var edges = _pieces.SelectMany(piece => piece.Contour.Select(
            (from, position) => new PlanEdge(from, piece.Contour[(position + 1) % piece.Contour.Length]))).ToList();
        var all = edges.ToHashSet();
        return [.. edges.Where(edge => !all.Contains(new PlanEdge(edge.To, edge.From)))];
    }
}
