using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using TheGrass.Presentation.View;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terraforming;

namespace TheGrass.Presentation.Tools;

/// <summary>A stretch of built wall to draw: a polyline in metres with one crown.</summary>
public sealed record BuiltWallRun(ImmutableArray<WorldPoint> Points, float CrownM);

/// <summary>The built walls of the latest publication, as runs along the lines drawn for them.</summary>
public sealed class BuiltWalls(TerrainHeightLayout layout)
{
    private readonly TerrainHeightLayout _layout = layout;

    /// <summary>The same object for as long as the walls do not change.</summary>
    public IReadOnlyList<BuiltWallRun> Runs { get; } = [];

    public void Apply(StepPublication publication) =>
        throw new NotImplementedException($"{publication.Shared<PublishedEarthworks>().Length} {_layout.WidthCells}");

    public void Take(ImmutableArray<StandingWall> walls) =>
        throw new NotImplementedException($"{walls.Length} {_layout.WidthCells}");
}
