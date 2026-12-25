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
/// (<see cref="StrokeBand.Outline"/>), with the class of the part of the stroke. The grid does not show (D37): the
/// command digs the cells of the band (<see cref="StrokeBand.Cells"/>), which may stick out of it or fall short. Where
/// two bands overlap, the pieces do too. The same set is given while the plan and the answer do not change, so the
/// drawing does not ask for the mesh again.
/// </summary>
public sealed class TrenchMarks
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
    public static PlanPieceSet Ghost(TerraformingPlan plan, Mm2 cursor)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Strokes.IsDefaultOrEmpty || plan.Strokes[^1].IsDefaultOrEmpty)
        {
            return PlanPieceSet.Empty;
        }

        var stroke = plan.Strokes[^1];
        var builder = new PieceSetBuilder();
        builder.Add(BandOf([stroke[^1], cursor], plan.WidthMm), PlanMarkClass.Unknown);
        return builder.ToSet();
    }

    private static TrenchMarkSet Build(TerraformingPlan plan, PreviewResult? result)
    {
        var strokes = plan.Strokes.IsDefault ? [] : plan.Strokes;
        var marks = new List<PlanMark>(strokes.Length);
        var builder = new PieceSetBuilder();
        for (var part = 0; part < strokes.Length; part++)
        {
            var (markClass, texts) = ClassAndTexts(part, result);
            marks.Add(new PlanMark(markClass, texts, [.. strokes[part].Select(PlanCut.MetresOf)]));
            builder.Add(BandOf(strokes[part], plan.WidthMm), markClass);
        }

        return new TrenchMarkSet(marks, builder.ToSet());
    }

    private static Mm2[][] BandOf(ImmutableArray<Mm2> axis, int widthMm) =>
        widthMm <= 0 || axis.IsDefaultOrEmpty ? [] : StrokeBand.Outline(axis.AsMemory(), widthMm);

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

/// <summary>The outline of a union of cells: its rings turned anticlockwise, as the pieces are.</summary>
internal static class CellOutline
{
    private readonly record struct Corner(int X, int Z);

    private readonly record struct Side(Corner From, Corner To);

    /// <summary>
    /// The outer ring of each island of the union, in the order of its cells (row by row), without the points that
    /// only continue a straight side. A hole of an island is not a ring: it is drawn filled
    /// [PREGUNTA: aplicada la recomendada — a band with a hole is a loop of the stroke, rare and without its own piece].
    /// </summary>
    public static IEnumerable<PlanPointMm[]> Rings(HashSet<GridCell> cells)
    {
        var sides = SidesOf(cells);
        var from = sides.GroupBy(side => side.From).ToDictionary(group => group.Key, group => group.ToList());
        var used = new HashSet<Side>();
        foreach (var start in sides.Where(used.Add))
        {
            var ring = Walk(start, from, used);
            if (AreaOf(ring) > 0)
            {
                yield return [.. WithoutStraightPoints(ring).Select(PointOf)];
            }
        }
    }

    // Each side of a cell that no cell of the union faces, with the cell on its left.
    private static List<Side> SidesOf(HashSet<GridCell> cells)
    {
        var sides = new List<Side>();
        foreach (var cell in cells.OrderBy(cell => cell.Z).ThenBy(cell => cell.X))
        {
            var (x, z) = (cell.X, cell.Z);
            if (!cells.Contains(new GridCell(x, z - 1)))
            {
                sides.Add(new Side(new Corner(x, z), new Corner(x + 1, z)));
            }

            if (!cells.Contains(new GridCell(x + 1, z)))
            {
                sides.Add(new Side(new Corner(x + 1, z), new Corner(x + 1, z + 1)));
            }

            if (!cells.Contains(new GridCell(x, z + 1)))
            {
                sides.Add(new Side(new Corner(x + 1, z + 1), new Corner(x, z + 1)));
            }

            if (!cells.Contains(new GridCell(x - 1, z)))
            {
                sides.Add(new Side(new Corner(x, z + 1), new Corner(x, z)));
            }
        }

        return sides;
    }

    // Where two cells touch only at a corner the walk turns to the left, so each island keeps its own ring.
    private static List<Corner> Walk(Side start, Dictionary<Corner, List<Side>> from, HashSet<Side> used)
    {
        var ring = new List<Corner> { start.From };
        var side = start;
        while (side.To != start.From)
        {
            ring.Add(side.To);
            var heading = side;
            side = from[side.To].Where(next => !used.Contains(next)).MaxBy(next => Cross(heading, next));
            used.Add(side);
        }

        return ring;
    }

    private static int Cross(Side first, Side second) =>
        ((first.To.X - first.From.X) * (second.To.Z - second.From.Z))
        - ((first.To.Z - first.From.Z) * (second.To.X - second.From.X));

    private static long AreaOf(List<Corner> ring) =>
        ring.Select((corner, position) =>
            ((long)corner.X * ring[(position + 1) % ring.Count].Z) - ((long)ring[(position + 1) % ring.Count].X * corner.Z))
            .Sum();

    private static List<Corner> WithoutStraightPoints(List<Corner> ring) =>
        [.. ring.Where((corner, position) =>
        {
            var before = ring[(position + ring.Count - 1) % ring.Count];
            var after = ring[(position + 1) % ring.Count];
            return ((corner.X - before.X) * (after.Z - corner.Z)) - ((corner.Z - before.Z) * (after.X - corner.X)) != 0;
        })];

    private static PlanPointMm PointOf(Corner corner) =>
        new(corner.X * GridResolve.CellSizeMm, corner.Z * GridResolve.CellSizeMm);
}
