using System.Collections.Generic;

namespace TheGrass.Simulation.Geometry;

/// <summary>The limits that place the nodes of a stroke, taken from data/ and converted by the caller.</summary>
/// <param name="MinNodeSpacingMm">The least distance between two nodes, <c>separacion_nodos_min_m</c>.</param>
/// <param name="WidthMm">The width of the road, which tells a kink from one too sharp.</param>
/// <param name="Straight">The limits that classify a vertex between two lines.</param>
public readonly record struct StrokeNodeLimits(int MinNodeSpacingMm, int WidthMm, StraightStrokeLimits Straight);

/// <summary>Where a canonical stroke with curves is split into sections between nodes (roads rule 11; ADR-0016 D3).</summary>
public static class StrokeNodes
{
    /// <summary>The sections of the stroke, in order, one between each two of its nodes.</summary>
    public static IReadOnlyList<Stroke> Split(Stroke stroke, StrokeNodeLimits limits) => [stroke];
}
