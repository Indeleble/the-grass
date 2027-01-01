using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.ModApi.Numerics;
using TheGrass.Simulation.Commands;
using TheGrass.Simulation.Geometry;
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
    /// <summary>Every cell under the width, level across: each one at the height of the axis beside it.</summary>
    public static ImmutableArray<TargetCell> Strip(GridShape shape, StripSource source, Func<Mm2, long, int> levelAt)
    {
        var rectangles = source.Pieces.SelectMany(piece => StrokeBand.Rectangles(piece, source.WidthMm)).ToArray();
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

    /// <summary>The strip with the cells that bear the ends of the decks it leaves, which may lie beside its width.
    /// One that bears two takes the lower.</summary>
    public static ImmutableArray<TargetCell> Bearing(
        GridShape shape, ImmutableArray<TargetCell> strip, IReadOnlyList<DeckEnd> decks)
    {
        if (decks.Count == 0)
        {
            return strip;
        }

        var levels = strip.ToDictionary(cell => cell.Cell, cell => cell.Target.Units);
        int? LevelOf(CellIndex cell) => levels.TryGetValue(cell, out var level) ? level : null;
        var bearing = decks.SelectMany(deck => deck.Bearing(shape, LevelOf))
            .GroupBy(cell => cell.Cell)
            .ToDictionary(cells => cells.Key, cells => cells.MinBy(cell => cell.Target.Units));

        return
        [
            .. strip.Where(cell => !bearing.ContainsKey(cell.Cell))
                .Concat(bearing.Values)
                .OrderBy(cell => cell.Cell.Value),
        ];
    }

    /// <summary>The strip with none of its cells over the decks it leaves.</summary>
    public static ImmutableArray<TargetCell> Under(
        ImmutableArray<TargetCell> strip, IReadOnlyList<DeckUnderside> decks) =>
        decks.Count == 0
            ? strip
            : [.. strip.Select(cell => LimitOf(cell.Cell, decks) is { } limit && limit < cell.Target.Units
                ? cell with { Target = new Elevation(limit) }
                : cell)];

    /// <summary>The lowest height the decks leave a cell, or null if it is under none.</summary>
    public static int? LimitOf(CellIndex cell, IReadOnlyList<DeckUnderside> decks) =>
        decks.Select(deck => deck.LimitOf(cell)).Min();

    /// <summary>The cells of the strip of a section already in the network, in ascending order.</summary>
    public static IEnumerable<CellIndex> StripCells(GridShape shape, ReadOnlyMemory<Mm2> axis, int widthMm) =>
        Strip(shape, new(axis, [axis], widthMm), (_, _) => 0).Select(cell => cell.Cell);

    /// <summary>The cells whose centre is under the width of the axis: where its area lies, without those only
    /// its axis crosses so that a narrow road has no gaps. In ascending order.</summary>
    public static IEnumerable<CellIndex> CellsUnder(GridShape shape, ReadOnlyMemory<Mm2> axis, int widthMm)
    {
        var runs = PathFootprint.Cells(
            [.. StrokeBand.Rectangles(axis, widthMm)], ReadOnlySpan<Mm2[]>.Empty, shape.WidthCells, shape.HeightCells);

        return CellsOf(runs, shape).Select(cell => cell.Index);
    }

    /// <summary>The centre of a cell of the map.</summary>
    public static Mm2 CentreOf(GridShape shape, CellIndex cell)
    {
        const int Half = GridResolve.CellSizeMm / 2;
        var at = shape.CellAt(cell);

        return new((at.X * GridResolve.CellSizeMm) + Half, (at.Z * GridResolve.CellSizeMm) + Half);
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
    public static (ReasonCode Rejection, Duration Work, Duration StockpilePreparation) WorkOf(
        WorkOrderEvaluation earthworks, long areaMm2, Duration workPerM2) => (
        earthworks.Reason,
        earthworks.Segments.Aggregate(
            RoadWorkCost.Surface(areaMm2, workPerM2).Work, (total, segment) => total + segment.Work),
        earthworks.StockpilePreparation);
}
