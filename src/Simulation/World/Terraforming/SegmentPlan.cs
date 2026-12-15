using System;
using System.Collections.Generic;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>A cell of an order: the level it has and the level the order asks for.</summary>
public readonly record struct PlannedCell(CellIndex Cell, Elevation Current, Elevation Target);

public enum SegmentKind
{
    Cut,
    Fill,
}

/// <summary>A part of an order that changes the ground in one go (terraforming, rule 3).</summary>
/// <param name="Id">Its position in the plan.</param>
/// <param name="Cells">In canonical order, only those that change.</param>
public sealed record PlannedSegment(int Id, SegmentKind Kind, IReadOnlyList<PlannedCell> Cells);

/// <summary>The segments of an order.</summary>
/// <remarks>
/// They lie on a lattice that starts at the origin of the map, and are numbered row by row of that lattice,
/// the cut of a mixed one before its fill.
/// </remarks>
public sealed class SegmentPlan
{
    private const double MmPerMetre = 1000;

    private SegmentPlan(IReadOnlyList<PlannedSegment> segments) => Segments = segments;

    public IReadOnlyList<PlannedSegment> Segments { get; }

    /// <summary>The clearing segments, which go before all the others; the id of one is its position.</summary>
    public IReadOnlyList<ClearingStore> Clearings { get; private set; } = [];

    /// <summary>Ids of the segments with a cell of the clearing: they wait for it.</summary>
    public IReadOnlyList<int> SegmentsTouching(int clearing)
    {
        var cells = Clearings[clearing].Cells.ToHashSet();
        return [.. Segments.Where(segment => segment.Cells.Any(cell => cells.Contains(cell.Cell))).Select(s => s.Id)];
    }

    /// <summary>The same plan with a clearing segment for each store the footprint treads on.</summary>
    public SegmentPlan WithClearings(IReadOnlyList<ClearingStore> stores)
    {
        ArgumentNullException.ThrowIfNull(stores);
        return new SegmentPlan(Segments) { Clearings = [.. stores] };
    }

    /// <param name="cells">The cells of the order, each once, in any order.</param>
    /// <exception cref="ArgumentException">A segment size that is not a whole number of cells.</exception>
    public static SegmentPlan Of(
        GridShape shape, TerraformingParameters parameters, ReadOnlySpan<PlannedCell> cells)
    {
        ArgumentNullException.ThrowIfNull(shape);
        ArgumentNullException.ThrowIfNull(parameters);

        var segments = new List<PlannedSegment>();
        foreach (var tile in Tiles(shape, SideCells(parameters), cells))
        {
            Add(segments, SegmentKind.Cut, tile.Where(cell => cell.Target.Units < cell.Current.Units));
            Add(segments, SegmentKind.Fill, tile.Where(cell => cell.Target.Units > cell.Current.Units));
        }

        return new SegmentPlan(segments);
    }

    private static int SideCells(TerraformingParameters parameters)
    {
        var cells = parameters.SegmentSizeM * MmPerMetre / GridResolve.CellSizeMm;
        if (cells < 1 || !double.IsInteger(cells))
        {
            throw new ArgumentException(
                $"A segment of {parameters.SegmentSizeM} m is not a whole number of cells.", nameof(parameters));
        }

        return (int)cells;
    }

    // Buckets over the bounding box of the order, so that the cost stays linear in its cells.
    private static IEnumerable<List<PlannedCell>> Tiles(
        GridShape shape, int sideCells, ReadOnlySpan<PlannedCell> cells)
    {
        if (cells.IsEmpty)
        {
            return [];
        }

        var positions = new GridCell[cells.Length];
        for (var i = 0; i < cells.Length; i++)
        {
            var position = shape.CellAt(cells[i].Cell);
            positions[i] = new GridCell(position.X / sideCells, position.Z / sideCells);
        }

        var minX = positions.Min(tile => tile.X);
        var minZ = positions.Min(tile => tile.Z);
        var width = positions.Max(tile => tile.X) - minX + 1;
        var tiles = new List<PlannedCell>?[width * (positions.Max(tile => tile.Z) - minZ + 1)];
        for (var i = 0; i < cells.Length; i++)
        {
            var slot = ((positions[i].Z - minZ) * width) + positions[i].X - minX;
            (tiles[slot] ??= []).Add(cells[i]);
        }

        return tiles.OfType<List<PlannedCell>>().Select(Sorted);
    }

    // A tile holds a bounded number of cells, so sorting each one does not break the linear cost.
    private static List<PlannedCell> Sorted(List<PlannedCell> tile)
    {
        tile.Sort((left, right) => left.Cell.Value.CompareTo(right.Cell.Value));
        return tile;
    }

    private static void Add(List<PlannedSegment> segments, SegmentKind kind, IEnumerable<PlannedCell> cells)
    {
        PlannedCell[] changing = [.. cells];
        if (changing.Length > 0)
        {
            segments.Add(new PlannedSegment(segments.Count, kind, changing));
        }
    }
}
