using System;
using TheGrass.Simulation.World.Terrain;

namespace TheGrass.Simulation.Water;

public sealed class WaterState
{
    public WaterState(GridShape shape) => ArgumentNullException.ThrowIfNull(shape);

    public int WaterAt(CellIndex cell) => throw new NotImplementedException();

    public void SetWater(CellIndex cell, int units) => throw new NotImplementedException();

    public double FlowAt(FaceIndex face) => throw new NotImplementedException();

    public void SetFlow(FaceIndex face, double flow) => throw new NotImplementedException();
}
