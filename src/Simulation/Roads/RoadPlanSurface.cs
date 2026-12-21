using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.World.Terraforming;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Roads;

/// <summary>The ids of the costs of a roads plan.</summary>
public static class RoadPlanCosts
{
    /// <summary>Reference work of the surface and the earthworks, in milliseconds (roads F5).</summary>
    public const string Work = "road_work";
}

/// <summary>The levels a plan section asks of terraforming.</summary>
/// <param name="Strip">The cells under its width, in ascending order of cell; none where it reuses a road.
/// </param>
/// <param name="Platforms">Those of the junctions it is a branch of; they prevail over the strip.</param>
public sealed record RoadSectionSurface(
    ImmutableArray<TargetCell> Strip, ImmutableArray<JunctionPlatform> Platforms);

/// <summary>What the strip of a section is laid from.</summary>
/// <param name="Axis">The whole axis of the section, which distances are measured along.</param>
/// <param name="Pieces">The parts of the axis that are built, those that reuse no road.</param>
internal readonly record struct StripSource(
    ReadOnlyMemory<Mm2> Axis, IReadOnlyList<ReadOnlyMemory<Mm2>> Pieces, int WidthMm)
{
    public long BuiltLengthMm => Pieces.Sum(piece => TerrainFollowingProfile.LengthsOf(piece.Span)[^1]);
}

/// <summary>The cells and the price of a plan section (roads rule 6 and F5). Pure.</summary>
internal static class RoadPlanSurface
{
    // A road not yet confirmed has no group: the last one the port takes, which no road reaches. A technical
    // value.
    private static readonly RoadGroupId PlannedGroup = new((1L << 62) - 1);

    /// <summary>Every cell under the width, level across: each one at the height of the axis beside it.</summary>
    public static ImmutableArray<TargetCell> Strip(GridShape shape, StripSource source, Func<Mm2, long, int> levelAt)
    {
        var rectangles = source.Pieces.SelectMany(piece => Rectangles(piece, source.WidthMm / 2)).ToArray();
        var axes = source.Pieces.Select(piece => piece.ToArray()).ToArray();
        var runs = PathFootprint.Cells(rectangles, axes, shape.WidthCells, shape.HeightCells);

        return
        [
            .. CellsOf(runs, shape).Select(cell => new TargetCell(
                cell.Index,
                new Elevation(levelAt(
                    cell.Centre, RoadPlanTopology.ClosestOn(source.Axis, cell.Centre).LengthAlongMm)))),
        ];
    }

    /// <summary>The cells whose centre is under the width of the axis: where its area lies, without those only
    /// its axis crosses so that a narrow road has no gaps. In ascending order.</summary>
    public static IEnumerable<CellIndex> CellsUnder(GridShape shape, ReadOnlyMemory<Mm2> axis, int widthMm)
    {
        var runs = PathFootprint.Cells(
            [.. Rectangles(axis, widthMm / 2)], ReadOnlySpan<Mm2[]>.Empty, shape.WidthCells, shape.HeightCells);

        return CellsOf(runs, shape).Select(cell => cell.Index);
    }

    /// <summary>The cells of the runs with their centres, in the order of the runs.</summary>
    public static IEnumerable<(CellIndex Index, Mm2 Centre)> CellsOf(CellRowRun[] runs, GridShape shape)
    {
        const int Half = GridResolve.CellSizeMm / 2;

        return runs.SelectMany(run => Enumerable.Range(run.FirstX, run.LastX - run.FirstX + 1).Select(column => (
            shape.IndexOf(new(column, run.Row)),
            new Mm2((column * GridResolve.CellSizeMm) + Half, (run.Row * GridResolve.CellSizeMm) + Half))));
    }

    /// <summary>The surface by its area, seen from above, and the earthworks by their segments.</summary>
    public static (ReasonCode Rejection, Duration Work) WorkOf(
        RoadSectionSurface surface, long areaMm2, Duration workPerM2, IRoadEarthworksReader earthworks)
    {
        var evaluation = earthworks.Evaluate(PlannedGroup, surface.Strip.AsSpan(), surface.Platforms);

        return (evaluation.Reason, evaluation.Segments.Aggregate(
            RoadWorkCost.Surface(areaMm2, workPerM2).Work, (total, segment) => total + segment.Work));
    }

    // One rectangle per chord of the axis, as wide as the road.
    private static IEnumerable<Mm2[]> Rectangles(ReadOnlyMemory<Mm2> axis, int halfMm)
    {
        var vertices = axis.ToArray();
        foreach (var (from, to) in vertices.Zip(vertices.Skip(1)))
        {
            var length = (long)Exact.Root((UInt128)RoadPlanTopology.SquaredDistance(from, to));
            if (length == 0)
            {
                continue;
            }

            var x = (int)Exact.Rounded((Int128)((long)from.Z - to.Z) * halfMm, length);
            var z = (int)Exact.Rounded((Int128)((long)to.X - from.X) * halfMm, length);
            yield return
            [
                new(from.X + x, from.Z + z), new(to.X + x, to.Z + z),
                new(to.X - x, to.Z - z), new(from.X - x, from.Z - z),
            ];
        }
    }
}
