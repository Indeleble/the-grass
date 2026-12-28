using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Presentation.Text;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>What is drawn of a terraforming plan: one mark per stroke and the pieces of its bands or areas.</summary>
public sealed record TrenchMarkSet(IReadOnlyList<PlanMark> Marks, PlanPieceSet Pieces)
{
    public static TrenchMarkSet Empty { get; } = new([], PlanPieceSet.Empty);
}

/// <summary>
/// What the drawing of a trench or a fill shows (stories 098 and 089b3): the band of each stroke of a trench, as wide as
/// asked (<see cref="StrokeBand.Outline"/>) and cut to the map, or the traced shape of each area
/// (<see cref="SimplePieces"/>), with the class of the part of the stroke. The grid does not show (D37): the command
/// works on cells, which may stick out of the shape or fall short. Where two strokes overlap, the pieces do too. The
/// same set is given while the plan and the answer do not change, so the drawing does not ask for the mesh again.
/// </summary>
public sealed class TrenchMarks(GridShape shape)
{
    private static readonly TextKey CalculatingKey = new("tools.status.calculating");
    private static readonly TextKey QueryFailedKey = new("tools.status.query_failed");

    private (TerraformingPlan Plan, PreviewResult? Result, int WithoutPiecesOf, TrenchMarkSet Set)? _last;

    /// <summary>The next set is another object, also for the same plan and answer, so its mesh is asked for again.
    /// </summary>
    public void Forget() => _last = null;

    /// <param name="result">What the preview answered; null while it calculates.</param>
    /// <param name="withoutPiecesOf">The stroke that has its mark and no pieces, as something else draws it; none with
    /// -1.</param>
    public TrenchMarkSet Of(TerraformingPlan plan, PreviewResult? result, int withoutPiecesOf = -1)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (_last is { } last && last.WithoutPiecesOf == withoutPiecesOf && ReferenceEquals(last.Result, result)
            && last.Plan.Equals(plan))
        {
            return last.Set;
        }

        var set = Build(plan, result, withoutPiecesOf);
        _last = (plan, result, withoutPiecesOf, set);
        return set;
    }

    /// <summary>
    /// What the cursor would add to the last stroke, which is not evaluated: in a trench the band from its last point
    /// (story 088b3); in an area the whole shape closed up to the cursor, or with a single vertex the band up to it
    /// (story 089b3). Empty without a stroke in progress or when it covers nothing; an area of two vertices or more that
    /// covers nothing shows the sides traced instead (<see cref="TracedSides"/>), as they must not go.
    /// </summary>
    /// <param name="firstSideWidthMm">The width of the first side of an area; a trench has its own.</param>
    public PlanPieceSet Ghost(
        TerraformingPlan plan, Mm2 cursor, PlanMarkClass markClass = PlanMarkClass.Unknown, int firstSideWidthMm = 0)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Strokes.IsDefaultOrEmpty || plan.Strokes[^1].Points.IsDefaultOrEmpty)
        {
            return PlanPieceSet.Empty;
        }

        var stroke = plan.Strokes[^1];
        var isArea = plan.Form == TerraformingForm.Area;
        if (isArea && stroke.Points.Length > 1)
        {
            var shapeToCursor = SimplePieces.Of([.. stroke.Points, cursor]);
            return shapeToCursor.Length > 0
                ? SetOf(shapeToCursor, markClass)
                : TracedSides(plan, markClass, firstSideWidthMm);
        }

        var side = stroke with
        {
            Points = [stroke.Points[^1], cursor],
            WidthMm = isArea ? firstSideWidthMm : stroke.WidthMm,
        };
        return SetOf(BandOf(side), markClass);
    }

    /// <summary>The band of the given width by the vertices of the last stroke, for an area that covers nothing yet.
    /// </summary>
    public PlanPieceSet TracedSides(TerraformingPlan plan, PlanMarkClass markClass, int widthMm)
    {
        ArgumentNullException.ThrowIfNull(plan);
        return SetOf(BandOf(plan.Strokes[^1] with { WidthMm = widthMm }), markClass);
    }

    private static PlanPieceSet SetOf(Mm2[][] rings, PlanMarkClass markClass)
    {
        var builder = new PieceSetBuilder();
        builder.Add(rings, markClass);
        return builder.ToSet();
    }

    private TrenchMarkSet Build(TerraformingPlan plan, PreviewResult? result, int withoutPiecesOf)
    {
        var strokes = plan.Strokes.IsDefault ? [] : plan.Strokes;
        var marks = new List<PlanMark>(strokes.Length);
        var builder = new PieceSetBuilder();
        for (var part = 0; part < strokes.Length; part++)
        {
            var (markClass, texts) = ClassAndTexts(part, result);
            var rings = RingsOf(plan.Form, strokes[part]);
            marks.Add(new PlanMark(markClass, texts, [.. strokes[part].Points.Select(PlanCut.MetresOf)])
            {
                LabelMetres = plan.Form == TerraformingForm.Area ? AreaLabelPoint.Of(rings) : null,
            });
            if (part != withoutPiecesOf)
            {
                builder.Add(rings, markClass);
            }
        }

        return new TrenchMarkSet(marks, builder.ToSet());
    }

    private Mm2[][] RingsOf(TerraformingForm form, TerraformingStroke stroke) =>
        form == TerraformingForm.Area && !stroke.Points.IsDefault
            ? SimplePieces.Of(stroke.Points.AsSpan())
            : BandOf(stroke);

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
