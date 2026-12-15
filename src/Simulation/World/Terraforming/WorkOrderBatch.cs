using System.Collections.Immutable;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.World.Terraforming;

/// <summary>One order of a batch: its area and the walls drawn with it.</summary>
public readonly record struct WorkOrderPart(
    ImmutableArray<TargetCell> Area, ImmutableArray<WallLine> Walls = default)
{
    public ImmutableArray<WallLine> Walls { get; init; } = Walls.IsDefault ? [] : Walls;
}

/// <summary>The batch an order was confirmed with; the default value is none.</summary>
public readonly record struct BatchId(long Value);
