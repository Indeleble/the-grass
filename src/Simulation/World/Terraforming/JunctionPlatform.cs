using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using TheGrass.Simulation.Geometry;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>The platform of a junction as its road gives it: a plane level across the slope and ramped along it
/// (terraforming, rule 8).</summary>
/// <param name="MaxRisePpm">`max_slope_deg` of the road, as a rise over a run in millionths.</param>
public sealed record JunctionPlatform(ImmutableArray<CellIndex> Cells, PlatformPlane Plane, int MaxRisePpm)
{
    /// <summary>Whether the slope of the plane, along the steepest way, is more than its road takes.</summary>
    internal bool IsTooSteep =>
        ((Int128)Plane.RiseEastPpm * Plane.RiseEastPpm) + ((Int128)Plane.RiseSouthPpm * Plane.RiseSouthPpm)
        > (Int128)MaxRisePpm * MaxRisePpm;

    /// <summary>The surface of an order: the levels of the strip, and over them those of the platforms at the
    /// centre of each of their cells. A cell of two platforms takes the first.</summary>
    internal static TargetCell[] Lay(
        ReadOnlySpan<TargetCell> strip, ImmutableArray<JunctionPlatform> platforms, GridShape shape)
    {
        var levels = new Dictionary<CellIndex, Elevation>();
        foreach (var platform in platforms.IsDefault ? [] : platforms)
        {
            foreach (var cell in platform.Cells)
            {
                levels.TryAdd(cell, new Elevation(platform.Plane.HeightAt(CentreOf(cell, shape))));
            }
        }

        var alongTheStrip = strip.ToArray().Where(cell => !levels.ContainsKey(cell.Cell));
        return
        [
            .. alongTheStrip
                .Concat(levels.Select(level => new TargetCell(level.Key, level.Value)))
                .OrderBy(cell => cell.Cell.Value),
        ];
    }

    // Also of a cell off the map, which the validation then refuses.
    private static Mm2 CentreOf(CellIndex cell, GridShape shape) => new(
        (cell.Value % shape.WidthCells * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2),
        (cell.Value / shape.WidthCells * GridResolve.CellSizeMm) + (GridResolve.CellSizeMm / 2));
}
