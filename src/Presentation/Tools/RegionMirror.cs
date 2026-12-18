using System;
using TheGrass.Simulation.Preview;
using TheGrass.Simulation.Publication;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Presentation.Tools;

/// <summary>The replica of the layers a plan is evaluated against: the relief and the column, occupancy and column
/// lock of the chunks of the tool's region.</summary>
public sealed class RegionMirror
{
    public RegionMirror(GridShape shape, int fillDepths) => throw new NotImplementedException();

    public void Apply(StepPublication publication) => throw new NotImplementedException();

    /// <summary>Whether every layer of the chunk has reached the replica.</summary>
    public bool HasArrived(int chunk) => throw new NotImplementedException();

    /// <summary>A copy of the chunk, or the one already taken if nothing of it changed.</summary>
    public CapturedChunk Take(int chunk) => throw new NotImplementedException();
}
