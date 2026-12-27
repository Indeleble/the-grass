using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Numerics;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Geometry;

namespace TheGrass.Presentation.Tools;

/// <summary>A point of a wall: where it is in metres, how low it reaches and its crown, in metres.</summary>
public readonly record struct WallStation(Vector2 Metres, float GroundM, float CrownM);

/// <summary>Consecutive points of a wall with no gap; whether the wall there is over its material's height.</summary>
public sealed record WallRun(ImmutableArray<WallStation> Stations, bool IsTooHigh);

/// <summary>The two heights of the ground a wall is drawn against, in metres.</summary>
/// <param name="CellHeightAt">The ground of a cell, asked at its centre: what the simulation builds against.</param>
/// <param name="DrawnHeightAt">The ground as it is seen at a point, where the lower edge is drawn.</param>
public sealed record WallGround(Func<WorldPoint, float> CellHeightAt, Func<WorldPoint, float> DrawnHeightAt);

/// <summary>The elevation of a free wall along its strokes (story 088d3a).</summary>
public static class WallProfile
{
    /// <returns>The crown of a plan that starts at this point, in units of elevation.</returns>
    public static int CrownOf(Mm2 first, int height, WallGround ground) => 0;

    /// <returns>The wall of all the strokes, with one crown, that of the first point of the first.</returns>
    public static ImmutableArray<WallRun> Of(
        IReadOnlyList<IReadOnlyList<Mm2>> strokes, int height, int maxHeight, WallGround ground) => [];

    /// <returns>The wall of a polyline under a given crown, in units of elevation.</returns>
    public static ImmutableArray<WallRun> Sample(
        IReadOnlyList<Mm2> line, int crown, WallGround ground, int maxHeight = int.MaxValue) => [];
}
